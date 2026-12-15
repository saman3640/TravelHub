using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// The two realtime paths: a raw WebSocket that the server keeps open, and a SignalR hub
/// that pushes a status change to the tenant group.
/// </summary>
[Collection(PostgresTestGroup.Name)]
public sealed class RealtimeTests : ApiTestBase, IDisposable
{
    private readonly ReservationApiFactory _factory;

    public RealtimeTests(PostgresFixture postgres) =>
        _factory = new ReservationApiFactory(postgres.ConnectionString);

    public void Dispose() => _factory.Dispose();

    private HttpClient Client => _factory.CreateClient();

    [PostgresFact]
    public async Task Given_a_websocket_handshake_When_it_is_accepted_Then_one_status_line_arrives()
    {
        var reservationId = await CreateReservation("WS-1");

        var wsClient = _factory.Server.CreateWebSocketClient();
        using var socket = await wsClient.ConnectAsync(
            new Uri(_factory.Server.BaseAddress, $"/ws/reservations/{reservationId}"),
            CancellationToken.None);

        Assert.Equal(WebSocketState.Open, socket.State);

        var buffer = new byte[8192];
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var received = await socket.ReceiveAsync(buffer, timeout.Token);

        var payload = Encoding.UTF8.GetString(buffer, 0, received.Count);
        var root = JsonDocument.Parse(payload).RootElement;

        Assert.True(root.TryGetProperty("status", out var status), payload);
        Assert.Equal(WebSocketMessageType.Text, received.MessageType);
        Assert.Equal("Pending", status.GetString());

        using var closeTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", closeTimeout.Token);
    }

    [PostgresFact]
    public async Task Given_a_connected_hub_When_the_reservation_is_cancelled_Then_the_tenant_group_receives_it()
    {
        var tenantId = Guid.NewGuid();
        var reservationId = await CreateReservation("HUB-1", tenantId);

        var received = new TaskCompletionSource<JsonElement>(TaskCreationOptions.RunContinuationsAsynchronously);

        await using var connection = new HubConnectionBuilder()
            .WithUrl(
                new Uri(_factory.Server.BaseAddress, "/hubs/reservations"),
                options =>
                {
                    options.Transports = HttpTransportType.LongPolling;
                    options.HttpMessageHandlerFactory = _ => _factory.Server.CreateHandler();
                })
            .Build();

        connection.On<JsonElement>("reservationChanged", view => received.TrySetResult(view));

        await connection.StartAsync();
        await connection.InvokeAsync("SubscribeTenant", tenantId);

        var response = await Client.PostAsync(
            $"/api/reservations/{reservationId}/cancel",
            Json(new { reason = "Customer changed plans" }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var pushed = await received.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal("Cancelled", pushed.GetProperty("status").GetString());
        Assert.Equal(tenantId, pushed.GetProperty("tenantId").GetGuid());
    }

    [PostgresFact]
    public async Task Given_SignalR_When_negotiation_runs_Then_it_returns_a_connection_id()
    {
        var response = await Client.PostAsync("/hubs/reservations/negotiate?negotiateVersion=1", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadJson(response);
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("connectionId").GetString()));
    }

    private async Task<Guid> CreateReservation(string code, Guid? tenantId = null)
    {
        var response = await Client.PostAsJsonAsync("/api/reservations", new
        {
            tenantId = tenantId ?? Guid.NewGuid(),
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
}
