using System.Net;
using System.Text;
using System.Text.Json;
using BuildingBlocks.ServiceDiscovery;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TravelHub.Gateway;
using Yarp.ReverseProxy.Forwarder;

namespace Gateway.UnitTests;

/// <summary>
/// Gateway behaviour without a real Consul or real downstream processes: the Consul HTTP
/// API and the downstream services are small handlers, and YARP, routing, load balancing,
/// rate limiting and configuration reload are the real code.
/// </summary>
public sealed class GatewayTests
{
    [Fact]
    public async Task Given_two_healthy_instances_When_config_is_built_Then_both_are_destinations_with_round_robin()
    {
        var consul = new StubConsul();
        consul.SetHealthy("wallet", "wallet-a", "wallet-b");
        var provider = CreateProvider(consul, consulEnabled: true);

        await provider.RefreshAsync(CancellationToken.None);

        var config = provider.GetConfig();

        var cluster = Assert.Single(config.Clusters);
        Assert.Equal("wallet", cluster.ClusterId);
        Assert.Equal("RoundRobin", cluster.LoadBalancingPolicy);
        Assert.Equal(2, cluster.Destinations!.Count);
        Assert.Contains(cluster.Destinations.Values, destination => destination.Address == "http://wallet-a:8080");
        Assert.Contains(cluster.Destinations.Values, destination => destination.Address == "http://wallet-b:8080");

        var route = Assert.Single(config.Routes);
        Assert.Equal("wallet", route.ClusterId);
        Assert.Equal("/api/wallets/{**catch-all}", route.Match.Path);
        Assert.Equal("sliding", route.RateLimiterPolicy);
    }

    [Fact]
    public async Task Given_two_instances_When_one_becomes_unhealthy_Then_only_the_healthy_one_remains_and_change_token_fires()
    {
        var consul = new StubConsul();
        consul.SetHealthy("wallet", "wallet-a", "wallet-b");
        var provider = CreateProvider(consul, consulEnabled: true);

        await provider.RefreshAsync(CancellationToken.None);
        var before = provider.GetConfig();
        Assert.Equal(2, before.Clusters[0].Destinations!.Count);

        consul.SetHealthy("wallet", "wallet-b");
        await provider.RefreshAsync(CancellationToken.None);

        var after = provider.GetConfig();
        Assert.True(before.ChangeToken.HasChanged);
        Assert.Single(after.Clusters[0].Destinations!);
        Assert.Equal("http://wallet-b:8080", after.Clusters[0].Destinations!.Values.Single().Address);
    }

    [Fact]
    public async Task Given_Consul_is_disabled_When_config_is_built_Then_static_destinations_are_used()
    {
        var consul = new StubConsul();
        var provider = CreateProvider(consul, consulEnabled: false, staticDestinations: new Dictionary<string, string[]>
        {
            ["wallet"] = ["http://localhost:5104"],
        });

        await provider.RefreshAsync(CancellationToken.None);

        var cluster = Assert.Single(provider.GetConfig().Clusters);
        Assert.Equal("http://localhost:5104", cluster.Destinations!.Values.Single().Address);
        Assert.Equal(0, consul.Calls);
    }

    [Fact]
    public async Task Given_a_healthy_gateway_When_requests_are_sent_Then_they_are_balanced_and_follow_healthy_instances()
    {
        var consul = new StubConsul();
        consul.SetHealthy("wallet", "wallet-a", "wallet-b");

        await using var factory = new GatewayFactory(consul, slidingPermitLimit: 100);
        var client = factory.CreateClient();

        var firstHosts = new List<string>();
        for (var index = 0; index < 6; index++)
        {
            var response = await client.GetAsync("/api/wallets");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            firstHosts.Add(await response.Content.ReadAsStringAsync());
            Assert.False(string.IsNullOrWhiteSpace(response.Headers.GetValues("X-Correlation-Id").SingleOrDefault()));
        }

        // Round robin: both instances served traffic.
        Assert.Contains("wallet-a", firstHosts);
        Assert.Contains("wallet-b", firstHosts);

        // One instance fails its Consul health check. The next refresh removes it.
        consul.SetHealthy("wallet", "wallet-b");
        await factory.Services.GetRequiredService<ConsulProxyConfigProvider>().RefreshAsync(CancellationToken.None);

        for (var index = 0; index < 4; index++)
        {
            var response = await client.GetAsync("/api/wallets");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("wallet-b", await response.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task Given_a_low_limit_When_a_client_sends_too_many_requests_Then_it_gets_429()
    {
        var consul = new StubConsul();
        consul.SetHealthy("wallet", "wallet-a");

        await using var factory = new GatewayFactory(consul, slidingPermitLimit: 2);
        var client = factory.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var index = 0; index < 5; index++)
        {
            statuses.Add((await client.GetAsync("/api/wallets")).StatusCode);
        }

        Assert.Contains(HttpStatusCode.TooManyRequests, statuses);
        Assert.Contains(HttpStatusCode.OK, statuses);
    }

    [Fact]
    public async Task Given_Consul_is_enabled_When_the_service_starts_and_stops_Then_it_registers_and_deregisters()
    {
        var handler = new RecordingHandler();
        var service = new ConsulServiceRegistration(
            "wallet",
            Options.Create(new ConsulOptions { Enabled = true, Address = "http://consul:8500", ServiceAddress = "wallet", ServicePort = 8080 }),
            new StubHttpClientFactory(handler),
            new ConfigurationBuilder().Build(),
            NullLogger<ConsulServiceRegistration>.Instance);

        await service.StartAsync(CancellationToken.None);
        await service.StopAsync(CancellationToken.None);

        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal("http://consul:8500/v1/agent/service/register", handler.Requests[0].Uri);
        Assert.Contains("\"Name\":\"wallet\"", handler.Requests[0].Body, StringComparison.Ordinal);
        Assert.Contains("\"HTTP\":\"http://wallet:8080/health\"", handler.Requests[0].Body, StringComparison.Ordinal);
        Assert.Equal("http://consul:8500/v1/agent/service/deregister/wallet-wallet-8080", handler.Requests[1].Uri);
    }

    private static ConsulProxyConfigProvider CreateProvider(
        StubConsul consul,
        bool consulEnabled,
        Dictionary<string, string[]>? staticDestinations = null)
    {
        var options = new GatewayOptions
        {
            ConsulEnabled = consulEnabled,
            ConsulAddress = "http://consul:8500",
            DefaultRateLimiterPolicy = "sliding",
            Services =
            [
                new GatewayServiceOptions { Name = "wallet", Prefixes = ["/api/wallets"] },
            ],
            StaticDestinations = staticDestinations ?? [],
        };

        return new ConsulProxyConfigProvider(
            Options.Create(options),
            new StubHttpClientFactory(consul.Handler),
            NullLogger<ConsulProxyConfigProvider>.Instance);
    }

    /// <summary>Answers the Consul health endpoint with the instances that are currently passing.</summary>
    private sealed class StubConsul
    {
        private readonly Dictionary<string, List<string>> _healthy = new(StringComparer.OrdinalIgnoreCase);

        public int Calls { get; private set; }

        public HttpMessageHandler Handler => new DelegateHandler(Respond);

        public void SetHealthy(string service, params string[] instances)
        {
            _healthy[service] = [.. instances];
        }

        private HttpResponseMessage Respond(HttpRequestMessage request)
        {
            Calls++;
            var segments = request.RequestUri!.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            var service = segments[^1];
            var instances = _healthy.GetValueOrDefault(service) ?? [];

            var entries = instances.Select(name => new
            {
                Service = new { ID = name, Service = service, Address = name, Port = 8080 },
                Node = new { Address = name },
            });

            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                // Consul returns PascalCase JSON (Go field names).
                Content = new StringContent(JsonSerializer.Serialize(entries), Encoding.UTF8, "application/json"),
                RequestMessage = request,
            };
        }
    }

    /// <summary>Sends every forwarded request to a fake downstream named like the target host.</summary>
    private sealed class DownstreamHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(request.RequestUri!.Host, Encoding.UTF8, "text/plain"),
                RequestMessage = request,
            });
    }

    private sealed class GatewayFactory(StubConsul consul, int slidingPermitLimit)
        : WebApplicationFactory<GatewayEntryPoint>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureTestServices(services =>
            {
                // PostConfigure runs after the appsettings binding, so the test keeps one clean service list.
                services.PostConfigure<GatewayOptions>(options =>
                {
                    options.ConsulEnabled = true;
                    options.ConsulAddress = "http://consul:8500";
                    options.RefreshSeconds = 3600;
                    options.DefaultRateLimiterPolicy = "sliding";
                    options.SlidingPermitLimit = slidingPermitLimit;
                    options.SlidingWindowSeconds = 60;
                    options.Services = [new GatewayServiceOptions { Name = "wallet", Prefixes = ["/api/wallets"] }];
                    options.StaticDestinations = [];
                });

                services.AddHttpClient("consul").ConfigurePrimaryHttpMessageHandler(() => consul.Handler);
                services.RemoveAll<IForwarderHttpClientFactory>();
                services.AddSingleton<IForwarderHttpClientFactory>(new TestForwarderFactory());
            });
        }
    }

    private sealed class TestForwarderFactory : IForwarderHttpClientFactory
    {
        public HttpMessageInvoker CreateClient(ForwarderHttpClientContext context) =>
            new(new DownstreamHandler(), disposeHandler: true);
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class DelegateHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<(string Uri, string Body)> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add((request.RequestUri!.ToString(), body));

            return new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage = request };
        }
    }
}
