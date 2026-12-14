using System.Security.Claims;

namespace BuildingBlocks.Security;

/// <summary>
/// The claim names of the TravelHub token. They are short and stable: a client reads
/// them, so a rename is a breaking change.
/// </summary>
public static class TravelHubClaims
{
    public const string Subject = "sub";

    public const string Name = "name";

    public const string TenantId = "tenant_id";

    public const string GsaId = "gsa_id";

    public const string Permission = "permission";

    public const string Scope = "scope";

    public static string? GetSubject(this ClaimsPrincipal principal) =>
        principal.FindFirst(Subject)?.Value;

    public static string? GetName(this ClaimsPrincipal principal) =>
        principal.FindFirst(Name)?.Value;

    /// <summary>Null for a platform operator or a service token.</summary>
    public static Guid? GetTenantId(this ClaimsPrincipal principal) =>
        ReadGuid(principal, TenantId);

    public static Guid? GetGsaId(this ClaimsPrincipal principal) =>
        ReadGuid(principal, GsaId);

    public static bool HasPermission(this ClaimsPrincipal principal, string permission) =>
        principal.HasClaim(Permission, permission);

    public static bool IsPlatformOperator(this ClaimsPrincipal principal) =>
        principal.HasPermission(Permissions.PlatformManageGsas);

    private static Guid? ReadGuid(ClaimsPrincipal principal, string claimType) =>
        Guid.TryParse(principal.FindFirst(claimType)?.Value, out var value) ? value : null;
}
