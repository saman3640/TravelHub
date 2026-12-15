using System.Text.Json;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Yarp.ReverseProxy.Configuration;

namespace TravelHub.Gateway;

/// <summary>
/// Builds the YARP route and cluster configuration from Consul. Every refresh asks
/// Consul for healthy instances only, so an instance that fails its health check
/// disappears from the destination list. The change token tells YARP to reload its
/// routes without a restart.
/// </summary>
public sealed partial class ConsulProxyConfigProvider(
    IOptions<GatewayOptions> options,
    IHttpClientFactory httpClientFactory,
    ILogger<ConsulProxyConfigProvider> logger) : IProxyConfigProvider, IHostedService, IDisposable
{
    private readonly object _gate = new();
    private Snapshot _snapshot = new([], []);
    private CancellationTokenSource? _stopping;

    public IProxyConfig GetConfig()
    {
        lock (_gate)
        {
            return _snapshot;
        }
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await RefreshAsync(cancellationToken);

        _stopping = new CancellationTokenSource();
        _ = RunRefreshLoopAsync(_stopping.Token);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _stopping?.Cancel();
        return Task.CompletedTask;
    }

    public void Dispose() => _stopping?.Dispose();

    /// <summary>Reads destinations and swaps the configuration. Calls may run one at a time.</summary>
    public async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var destinations = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        foreach (var service in settings.Services)
        {
            string[] addresses;

            try
            {
                addresses = settings.ConsulEnabled
                    ? await ResolveFromConsulAsync(service.Name, cancellationToken)
                    : StaticDestinations(service.Name);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                LogConsulQueryFailed(logger, service.Name, exception);

                // Keep the last known destinations on a Consul outage; do not drop traffic.
                continue;
            }

            destinations[service.Name] = addresses.ToList();
        }

        var snapshot = BuildSnapshot(destinations);

        lock (_gate)
        {
            var previous = _snapshot;
            _snapshot = snapshot;
            previous.SignalChanged();
        }
    }

    private string[] StaticDestinations(string serviceName) =>
        options.Value.StaticDestinations.TryGetValue(serviceName, out var addresses)
            ? addresses
            : [];

    private async Task<string[]> ResolveFromConsulAsync(string serviceName, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        using var client = httpClientFactory.CreateClient("consul");
        var url = $"{settings.ConsulAddress.TrimEnd('/')}/v1/health/service/{Uri.EscapeDataString(serviceName)}?passing=true";

        using var response = await client.GetAsync(url, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var addresses = new List<string>();

        foreach (var entry in document.RootElement.EnumerateArray())
        {
            var service = entry.GetProperty("Service");
            var port = service.GetProperty("Port").GetInt32();
            var address = service.TryGetProperty("Address", out var serviceAddress)
                && !string.IsNullOrWhiteSpace(serviceAddress.GetString())
                    ? serviceAddress.GetString()
                    : entry.GetProperty("Node").GetProperty("Address").GetString();

            if (string.IsNullOrWhiteSpace(address) || port <= 0)
            {
                continue;
            }

            var uri = $"http://{address}:{port}";

            if (!addresses.Contains(uri, StringComparer.OrdinalIgnoreCase))
            {
                addresses.Add(uri);
            }
        }

        return [.. addresses];
    }

    private Snapshot BuildSnapshot(Dictionary<string, List<string>> destinations)
    {
        var settings = options.Value;
        var clusters = new List<ClusterConfig>();
        var routes = new List<RouteConfig>();

        foreach (var service in settings.Services)
        {
            if (!destinations.TryGetValue(service.Name, out var addresses) || addresses.Count == 0)
            {
                // No healthy instance: the route is not published, so the gateway answers 404.
                continue;
            }

            clusters.Add(new ClusterConfig
            {
                ClusterId = service.Name,
                LoadBalancingPolicy = "RoundRobin",
                Destinations = addresses
                    .Select((address, index) => new KeyValuePair<string, DestinationConfig>(
                        $"{service.Name}-{index}",
                        new DestinationConfig { Address = address }))
                    .ToDictionary(pair => pair.Key, pair => pair.Value),
                HealthCheck = new HealthCheckConfig
                {
                    Active = new ActiveHealthCheckConfig
                    {
                        Enabled = true,
                        Path = "/health",
                        Interval = TimeSpan.FromSeconds(10),
                        Timeout = TimeSpan.FromSeconds(3),
                        Policy = "ConsecutiveFailures",
                    },
                    Passive = new PassiveHealthCheckConfig
                    {
                        Enabled = true,
                        Policy = "TransportFailureRate",
                    },
                },
            });

            foreach (var prefix in service.Prefixes)
            {
                routes.Add(new RouteConfig
                {
                    RouteId = $"{service.Name}:{prefix}",
                    ClusterId = service.Name,
                    Match = new RouteMatch { Path = $"{prefix.TrimEnd('/')}/{{**catch-all}}" },
                    RateLimiterPolicy = settings.DefaultRateLimiterPolicy,
                });
            }
        }

        return new Snapshot(routes, clusters);
    }

    private async Task RunRefreshLoopAsync(CancellationToken cancellationToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, options.Value.RefreshSeconds));

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, cancellationToken);
                await RefreshAsync(cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception exception)
            {
                LogRefreshFailed(logger, exception);
            }
        }
    }

    private sealed class Snapshot : IProxyConfig, IDisposable
    {
        private readonly CancellationTokenSource _change = new();

        public Snapshot(IReadOnlyList<RouteConfig> routes, IReadOnlyList<ClusterConfig> clusters)
        {
            Routes = routes;
            Clusters = clusters;
            ChangeToken = new CancellationChangeToken(_change.Token);
        }

        public IReadOnlyList<RouteConfig> Routes { get; }

        public IReadOnlyList<ClusterConfig> Clusters { get; }

        public IChangeToken ChangeToken { get; }

        public void SignalChanged() => _change.Cancel();

        public void Dispose() => _change.Dispose();
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not read healthy instances of {ServiceName} from Consul. Last known list stays active.")]
    private static partial void LogConsulQueryFailed(ILogger logger, string serviceName, Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "The Consul configuration refresh failed.")]
    private static partial void LogRefreshFailed(ILogger logger, Exception exception);
}
