using System.Globalization;
using BuildingBlocks.Domain.Exceptions;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Security;

/// <summary>
/// Guards the {tenantId} in the route. A token for tenant A cannot read tenant B,
/// even when the URL is correct. The answer is 404 so the caller cannot probe.
/// </summary>
public sealed class TenantIsolationFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;

        if (httpContext.User.IsPlatformOperator())
        {
            return await next(context);
        }

        httpContext.Request.RouteValues.TryGetValue("tenantId", out var routeValue);

        if (!Guid.TryParse(Convert.ToString(routeValue, CultureInfo.InvariantCulture), out var requestedTenantId))
        {
            return await next(context);
        }

        var ownTenantId = httpContext.User.GetTenantId();

        if (ownTenantId is null || ownTenantId != requestedTenantId)
        {
            throw DomainException.Create("tenant.not_found", "The tenant was not found.");
        }

        return await next(context);
    }
}
