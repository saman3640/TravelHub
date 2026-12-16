using System.Globalization;
using System.Net;
using System.Text.Json;
using BuildingBlocks.Contracts;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// Contract tests protect the shape that another service or client depends on.
/// A breaking change to the JSON field names fails here before it reaches a consumer.
/// </summary>
public sealed class MessageContractTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Given_PaymentCompletedIntegrationEvent_When_serialized_Then_the_json_contract_is_stable()
    {
        var eventId = Guid.NewGuid();
        var paymentId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var contract = new PaymentCompletedIntegrationEvent(
            eventId,
            paymentId,
            tenantId,
            120.50m,
            "USD",
            "RES-100",
            "SIM-1",
            DateTimeOffset.Parse("2026-01-01T00:00:00+00:00", CultureInfo.InvariantCulture));

        var json = JsonSerializer.Serialize(contract, JsonOptions);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        Assert.Equal(eventId, root.GetProperty("eventId").GetGuid());
        Assert.Equal(paymentId, root.GetProperty("paymentId").GetGuid());
        Assert.Equal(tenantId, root.GetProperty("tenantId").GetGuid());
        Assert.Equal(120.50m, root.GetProperty("amount").GetDecimal());
        Assert.Equal("USD", root.GetProperty("currency").GetString());
        Assert.Equal("RES-100", root.GetProperty("reference").GetString());
        Assert.Equal("SIM-1", root.GetProperty("providerReference").GetString());
        Assert.Equal("wallet", root.GetProperty("source").GetString());

        var roundtrip = JsonSerializer.Deserialize<PaymentCompletedIntegrationEvent>(json, JsonOptions);
        Assert.Equal(contract, roundtrip);
    }

    [Fact]
    public void Given_every_integration_event_When_it_is_created_Then_it_has_an_id_a_time_and_a_source()
    {
        var now = DateTimeOffset.Parse("2026-01-01T00:00:00+00:00", CultureInfo.InvariantCulture);
        var events = new IIntegrationEvent[]
        {
            new PaymentCompletedIntegrationEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 10m, "USD", "R-1", "SIM-2", now),
            new ReservationSubmittedIntegrationEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "RES-1", 10m, "USD", now),
            new ReservationConfirmedIntegrationEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "PROV-1", now),
            new ReservationFailedIntegrationEvent(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "declined", now),
        };

        foreach (var integrationEvent in events)
        {
            Assert.NotEqual(Guid.Empty, integrationEvent.EventId);
            Assert.Equal(now, integrationEvent.OccurredOn);
            Assert.False(string.IsNullOrWhiteSpace(integrationEvent.Source));
        }
    }
}

[Collection(PostgresTestGroup.Name)]
public sealed class OpenApiContractTests(PostgresFixture postgres)
{
    [PostgresFact]
    public async Task Given_reservation_api_When_the_openapi_document_is_read_Then_reservation_paths_are_published()
    {
        using var factory = new ReservationApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var document = await response.Content.ReadAsStringAsync();
        Assert.Contains("/api/reservations", document, StringComparison.Ordinal);
    }
}
