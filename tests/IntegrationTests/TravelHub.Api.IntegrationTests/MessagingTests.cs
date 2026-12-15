using System.Net;
using System.Net.Http.Json;
using BuildingBlocks.Contracts;
using BuildingBlocks.Messaging.Inbox;
using BuildingBlocks.Messaging.Outbox;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Reservation.Infrastructure;
using Wallet.Infrastructure;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// Messaging on a real PostgreSQL with the MassTransit in-memory transport. The broker
/// itself (RabbitMQ) is not reachable in this environment, so the transport is the only
/// part replaced; outbox table, dispatcher, inbox unique key and the consumer are real.
/// </summary>
[Collection(PostgresTestGroup.Name)]
public sealed class MessagingTests : ApiTestBase, IDisposable
{
    private readonly WalletApiFactory _walletFactory;
    private readonly ReservationApiFactory _reservationFactory;

    public MessagingTests(PostgresFixture postgres)
    {
        _walletFactory = new WalletApiFactory(postgres.ConnectionString);
        _reservationFactory = new ReservationApiFactory(postgres.ConnectionString);
    }

    public void Dispose()
    {
        _walletFactory.Dispose();
        _reservationFactory.Dispose();
    }

    [PostgresFact]
    public async Task Given_a_succeeded_payment_When_it_is_created_Then_the_outbox_row_is_published()
    {
        var client = _walletFactory.CreateClient();

        var response = await PostWithKey(
            client,
            "/api/payments",
            new { tenantId = Guid.NewGuid(), amount = 120m, currency = "USD", reference = "RES-100" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var paymentId = (await ReadJson(response)).GetProperty("id").GetGuid();

        // The dispatcher polls every 500 ms and publishes the row to the bus.
        OutboxMessage? published = null;

        for (var attempt = 0; attempt < 40 && published is null; attempt++)
        {
            await Task.Delay(250);

            using var scope = _walletFactory.Services.CreateScope();
            var wallet = scope.ServiceProvider.GetRequiredService<WalletDbContext>();
            var rows = await wallet.OutboxMessages.AsNoTracking()
                .Where(message => message.ProcessedOn != null)
                .ToListAsync();

            published = rows.FirstOrDefault(message => message.Payload.Contains(paymentId.ToString(), StringComparison.OrdinalIgnoreCase));
        }

        Assert.NotNull(published);
        Assert.Contains(nameof(PaymentCompletedIntegrationEvent), published!.Type);
        Assert.Equal(0, published.Attempts);
        Assert.Contains("RES-100", published.Payload);
    }

    [PostgresFact]
    public async Task Given_a_pending_reservation_When_PaymentCompleted_arrives_Then_it_is_confirmed_once()
    {
        var client = _reservationFactory.CreateClient();
        var tenantId = Guid.NewGuid();
        var reservationId = await CreateReservation(client, tenantId, "PAY-1");

        var completed = new PaymentCompletedIntegrationEvent(
            Guid.NewGuid(),
            Guid.NewGuid(),
            tenantId,
            99m,
            "USD",
            "PAY-1",
            "SIM-777",
            DateTimeOffset.UtcNow);

        await PublishAsync(completed);

        var confirmed = await WaitForStatusAsync(client, reservationId, "Confirmed");
        Assert.Equal("SIM-777", confirmed.GetProperty("providerReference").GetString());

        // The same message again is dropped by the inbox. A new message with another
        // provider reference finds the reservation already Confirmed and changes nothing.
        await PublishAsync(completed);
        await PublishAsync(completed with { EventId = Guid.NewGuid(), ProviderReference = "SIM-999" });
        await Task.Delay(500);

        var again = await ReadJson(await client.GetAsync($"/api/reservations/{reservationId}"));
        Assert.Equal("Confirmed", again.GetProperty("status").GetString());
        Assert.Equal("SIM-777", again.GetProperty("providerReference").GetString());
    }

    [PostgresFact]
    public async Task Given_the_same_message_id_When_the_inbox_claims_it_twice_Then_the_second_claim_is_rejected()
    {
        using var scope = _reservationFactory.Services.CreateScope();
        var inbox = scope.ServiceProvider.GetRequiredService<IInboxStore>();
        var messageId = Guid.NewGuid();
        const string consumer = "test.consumer";

        Assert.True(await inbox.TryBeginAsync(consumer, messageId, CancellationToken.None));
        Assert.False(await inbox.TryBeginAsync(consumer, messageId, CancellationToken.None));

        // A failed handle releases the claim so a broker retry can run again.
        await inbox.ReleaseAsync(consumer, messageId, CancellationToken.None);
        Assert.True(await inbox.TryBeginAsync(consumer, messageId, CancellationToken.None));
    }

    private async Task PublishAsync(PaymentCompletedIntegrationEvent message)
    {
        using var scope = _reservationFactory.Services.CreateScope();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();
        await publisher.Publish(message);
    }

    private static async Task<Guid> CreateReservation(HttpClient client, Guid tenantId, string code)
    {
        var response = await client.PostAsJsonAsync("/api/reservations", new
        {
            tenantId,
            code,
            customerEmail = "guest@example.com",
            items = new object[]
            {
                new
                {
                    description = "Flight",
                    start = "2026-06-01T08:00:00Z",
                    end = "2026-06-01T10:00:00Z",
                    amount = 99m,
                    currency = "USD",
                },
            },
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }

    private static async Task<System.Text.Json.JsonElement> WaitForStatusAsync(
        HttpClient client,
        Guid reservationId,
        string expectedStatus)
    {
        System.Text.Json.JsonElement body = default;

        for (var attempt = 0; attempt < 40; attempt++)
        {
            await Task.Delay(250);
            body = await ReadJson(await client.GetAsync($"/api/reservations/{reservationId}"));

            if (body.GetProperty("status").GetString() == expectedStatus)
            {
                return body;
            }
        }

        return body;
    }
}
