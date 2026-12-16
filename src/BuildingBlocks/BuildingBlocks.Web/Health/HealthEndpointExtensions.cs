using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Routing;

namespace BuildingBlocks.Web.Health;

/// <summary>
/// The three health endpoints used by Compose, Consul and Kubernetes probes:
/// <c>/health</c> (all checks), <c>/health/live</c> (process is alive) and
/// <c>/health/ready</c> (dependencies are reachable).
/// </summary>
public static class HealthEndpointExtensions
{
    public static IEndpointRouteBuilder MapTravelHubHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health");
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        endpoints.MapHealthChecks("/health/ready");

        return endpoints;
    }
}
