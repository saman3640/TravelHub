using BuildingBlocks.Observability;
using System.Threading.RateLimiting;
using BuildingBlocks.Web;
using BuildingBlocks.Web.Health;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using TravelHub.Gateway;
using Yarp.ReverseProxy.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.AddTravelHubObservability("gateway");

var gatewaySection = builder.Configuration.GetSection(GatewayOptions.SectionName);

builder.Services.Configure<GatewayOptions>(gatewaySection);
builder.Services.AddHttpClient("consul");

// The config provider fills YARP routes and clusters from Consul (or static destinations).
builder.Services.AddSingleton<ConsulProxyConfigProvider>();
builder.Services.AddSingleton<IProxyConfigProvider>(provider => provider.GetRequiredService<ConsulProxyConfigProvider>());
builder.Services.AddHostedService(provider => provider.GetRequiredService<ConsulProxyConfigProvider>());

builder.Services.AddReverseProxy();
builder.Services.AddHealthChecks();

builder.Services.AddRateLimiter(options =>
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests);

// Limits come from IOptions so configuration overrides (tests, environment) apply.
builder.Services.AddOptions<RateLimiterOptions>().Configure<IOptions<GatewayOptions>>((options, gatewayOptions) =>
{
    var settings = gatewayOptions.Value;

    options.AddFixedWindowLimiter("fixed", limiter =>
    {
        limiter.PermitLimit = settings.FixedWindowPermitLimit;
        limiter.Window = TimeSpan.FromSeconds(settings.FixedWindowSeconds);
        limiter.QueueLimit = 0;
    });

    options.AddSlidingWindowLimiter("sliding", limiter =>
    {
        limiter.PermitLimit = settings.SlidingPermitLimit;
        limiter.Window = TimeSpan.FromSeconds(settings.SlidingWindowSeconds);
        limiter.SegmentsPerWindow = 5;
        limiter.QueueLimit = 0;
    });

    options.AddConcurrencyLimiter("concurrency", limiter =>
    {
        limiter.PermitLimit = 100;
        limiter.QueueLimit = 0;
        limiter.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });
});

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseRateLimiter();
app.MapTravelHubHealthChecks();
app.MapReverseProxy();

app.Run();

namespace TravelHub.Gateway
{
    /// <summary>Marker type for the integration test factory.</summary>
    public sealed class GatewayEntryPoint;
}
