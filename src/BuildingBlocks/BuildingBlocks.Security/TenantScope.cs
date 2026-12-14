using System.Security.Claims;
using BuildingBlocks.Domain.Exceptions;

namespace BuildingBlocks.Security;

/// <summary>
/// Turns the token into the one tenant the caller may touch. A platform operator may
/// ask for any tenant. A tenant user is fixed to the tenant in the token.
/// A mismatch is a 404, not a 403: the caller must not learn that the row exists.
/// </summary>
public static class TenantScope
{
    public static Guid? Resolve(this ClaimsPrincipal principal, Guid? requestedTenantId)
    {
        if (principal.IsPlatformOperator())
        {
            return requestedTenantId;
        }

        var ownTenantId = principal.GetTenantId();

        if (ownTenantId is null)
        {
            throw DomainException.Create(
                "tenant.forbidden",
                "This token has no tenant scope.");
        }

        if (requestedTenantId is not null && requestedTenantId != ownTenantId)
        {
            throw DomainException.Create("tenant.not_found", "The tenant was not found.");
        }

        return ownTenantId;
    }
}
