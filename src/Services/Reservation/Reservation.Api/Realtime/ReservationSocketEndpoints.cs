using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Security;
using Reservation.Application.Queries;
using Reservation.Application.Views;

namespace Reservation.Api.Realtime;

/// <summary>
/// A raw WebSocket, without SignalR. The client opens a socket, and the server writes
/// one JSON line per second until the client closes. It shows the handshake, frames,
/// close codes and how to handle a client that goes away.
/// </summary>
public static class ReservationSocketEndpoints
{
    private const int PollMilliseconds = 1000;
    private static readonly TimeSpan CloseTimeout = TimeSpan.FromSeconds(2);

    // Same casing as the REST answers; a client must not learn two shapes.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static IEndpointRouteBuilder MapReservationSocketEndpoints(this IEndpointRouteBuilder app)
    {
        app.Map("/ws/reservations/{reservationId:guid}", Watch)
            .WithTags("Realtime")
            .RequireAuthorization(Permissions.ReservationRead);

        return app;
    }

    private static async Task Watch(
        HttpContext context,
        Guid reservationId,
        ISender sender)
    {
        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsync("This endpoint needs a WebSocket handshake.");
            return;
        }

        using var socket = await context.WebSockets.AcceptWebSocketAsync();

        var tenantScope = context.User.Resolve(null);
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
        var cancellationToken = stopping.Token;

        // A WebSocket server must read from the socket too. Otherwise it never sees the
        // client's Close frame, and the close handshake never completes.
        var monitor = MonitorClientAsync(socket, stopping);

        try
        {
            while (socket.State == WebSocketState.Open && !cancellationToken.IsCancellationRequested)
            {
                var view = await sender.SendAsync(
                    new GetReservationQuery(reservationId, tenantScope),
                    cancellationToken);

                await SendAsync(socket, JsonSerializer.Serialize(view, Json), cancellationToken);

                await Task.Delay(PollMilliseconds, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // The client went away or the host is stopping.
        }
        catch (WebSocketException)
        {
            // The peer dropped the connection; the monitor task already stopped the loop.
        }
        catch (DomainException exception)
        {
            if (socket.State == WebSocketState.Open)
            {
                await SendAsync(socket, JsonSerializer.Serialize(new { code = exception.Code }, Json), CancellationToken.None);
            }
        }
        finally
        {
            await CloseQuietlyAsync(socket, monitor);
        }
    }

    private static async Task MonitorClientAsync(WebSocket socket, CancellationTokenSource stopping)
    {
        var buffer = new byte[256];

        try
        {
            while (socket.State == WebSocketState.Open)
            {
                var result = await socket.ReceiveAsync(buffer, stopping.Token);
                if (result.MessageType == WebSocketMessageType.Close)
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (WebSocketException)
        {
        }
        finally
        {
            stopping.Cancel();
        }
    }

    private static async Task CloseQuietlyAsync(WebSocket socket, Task monitor)
    {
        try
        {
            await monitor.WaitAsync(CloseTimeout);
        }
        catch (TimeoutException)
        {
        }

        if (socket.State is not (WebSocketState.Open or WebSocketState.CloseReceived))
        {
            return;
        }

        using var timeout = new CancellationTokenSource(CloseTimeout);

        try
        {
            // CloseOutputAsync sends the Close frame and does not wait for the peer.
            await socket.CloseOutputAsync(
                WebSocketCloseStatus.NormalClosure,
                "The server stopped watching.",
                timeout.Token);
        }
        catch (OperationCanceledException)
        {
            socket.Abort();
        }
        catch (WebSocketException)
        {
        }
    }

    private static Task SendAsync(WebSocket socket, string payload, CancellationToken cancellationToken) =>
        socket.SendAsync(
            new ArraySegment<byte>(Encoding.UTF8.GetBytes(payload)),
            WebSocketMessageType.Text,
            endOfMessage: true,
            cancellationToken);
}
