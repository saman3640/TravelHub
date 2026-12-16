using Admin.Web.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

namespace Admin.Web.Services;

/// <summary>
/// Keeps one SignalR connection to the Reservation hub through the Gateway. The hub puts
/// a tenant user in its own group; a platform operator subscribes to the tenants it is
/// watching. The connection reconnects automatically and never logs the token.
/// </summary>
public sealed partial class ReservationRealtimeService(
    GatewayApiClient apiClient,
    ILogger<ReservationRealtimeService> logger) : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly HashSet<Guid> _tenantIds = [];
    private HubConnection? _connection;

    public event Action<ReservationView>? ReservationChanged;

    public event Action? StateChanged;

    public string State { get; private set; } = "disconnected";

    public bool IsConnected => State == "connected";

    public IReadOnlyCollection<Guid> SubscribedTenants => _tenantIds;

    public async Task StartAsync(IEnumerable<Guid> tenantIds, CancellationToken cancellationToken = default)
    {
        if (_connection is null)
        {
            var url = $"{apiClient.GatewayBaseUrl}/hubs/reservations";
            _connection = new HubConnectionBuilder()
                .WithUrl(url, options =>
                {
                    options.AccessTokenProvider = async () => await apiClient.GetAccessTokenAsync(cancellationToken);
                })
                .WithAutomaticReconnect()
                .Build();

            _connection.On<ReservationView>("reservationChanged", view =>
            {
                ReservationChanged?.Invoke(view);
            });

            _connection.Reconnecting += _ =>
            {
                State = "reconnecting";
                StateChanged?.Invoke();
                return Task.CompletedTask;
            };

            _connection.Reconnected += async _ =>
            {
                State = "connected";
                StateChanged?.Invoke();

                // Groups are per connection; after a reconnect the hub must be asked again.
                await SubscribeMissingAsync(cancellationToken);
            };

            _connection.Closed += _ =>
            {
                State = "disconnected";
                StateChanged?.Invoke();
                return Task.CompletedTask;
            };
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_connection.State == HubConnectionState.Disconnected)
            {
                try
                {
                    await _connection.StartAsync(cancellationToken);
                    State = "connected";
                }
                catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException or TimeoutException)
                {
                    State = "disconnected";
                    LogConnectFailed(logger, exception);
                }
            }
        }
        finally
        {
            _gate.Release();
            StateChanged?.Invoke();
        }

        await SyncSubscriptionsAsync(tenantIds, cancellationToken);
    }

    public async Task SyncSubscriptionsAsync(IEnumerable<Guid> tenantIds, CancellationToken cancellationToken = default)
    {
        if (_connection is null || _connection.State != HubConnectionState.Connected)
        {
            return;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            foreach (var tenantId in tenantIds.Distinct())
            {
                if (_tenantIds.Add(tenantId))
                {
                    try
                    {
                        await _connection.InvokeAsync("SubscribeTenant", tenantId, cancellationToken);
                    }
                    catch (HubException exception)
                    {
                        _tenantIds.Remove(tenantId);
                        LogSubscriptionRejected(logger, exception);
                    }
                }
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task SubscribeMissingAsync(CancellationToken cancellationToken)
    {
        if (_connection is null)
        {
            return;
        }

        foreach (var tenantId in _tenantIds.ToList())
        {
            try
            {
                await _connection.InvokeAsync("SubscribeTenant", tenantId, cancellationToken);
            }
            catch (Exception exception) when (exception is HubException or InvalidOperationException)
            {
                LogResubscribeFailed(logger, exception);
            }
        }
    }

    /// <summary>Closes the connection when the Reservations page goes away.</summary>
    public async Task StopAsync()
    {
        if (_connection is null)
        {
            return;
        }

        await _gate.WaitAsync();
        try
        {
            await _connection.DisposeAsync();
            _connection = null;
            _tenantIds.Clear();
            State = "disconnected";
            StateChanged?.Invoke();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _gate.Dispose();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The SignalR connection to the Reservation hub failed.")]
    private static partial void LogConnectFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The hub rejected a tenant subscription.")]
    private static partial void LogSubscriptionRejected(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Re-subscribing to a tenant group failed.")]
    private static partial void LogResubscribeFailed(ILogger logger, Exception exception);
}
