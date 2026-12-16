using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;

namespace Admin.Web.Security;

public sealed record ParsedAccessToken(
    string? Subject,
    string? Name,
    Guid? TenantId,
    Guid? GsaId,
    string? Scope,
    IReadOnlyList<string> Permissions,
    DateTimeOffset ExpiresAt);

/// <summary>
/// Reads the claims of a TravelHub access token without checking its signature. The
/// signature check stays on the APIs. The Admin app copies the claims into an encrypted
/// cookie so the UI can hide what the caller may not use; the API still enforces every rule.
/// </summary>
public static class JwtClaimsReader
{
    public static ParsedAccessToken? TryRead(string? accessToken)
    {
        if (string.IsNullOrWhiteSpace(accessToken))
        {
            return null;
        }

        var parts = accessToken.Split('.');
        if (parts.Length != 3)
        {
            return null;
        }

        try
        {
            var payload = parts[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + ((4 - (payload.Length % 4)) % 4), '=');

            using var document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
            var root = document.RootElement;

            var permissions = new List<string>();
            if (root.TryGetProperty("permission", out var permission))
            {
                if (permission.ValueKind == JsonValueKind.Array)
                {
                    foreach (var item in permission.EnumerateArray())
                    {
                        if (item.GetString() is { Length: > 0 } value)
                        {
                            permissions.Add(value);
                        }
                    }
                }
                else if (permission.GetString() is { Length: > 0 } single)
                {
                    permissions.Add(single);
                }
            }

            return new ParsedAccessToken(
                ReadString(root, "sub"),
                ReadString(root, "name"),
                ReadGuid(root, "tenant_id"),
                ReadGuid(root, "gsa_id"),
                ReadString(root, "scope"),
                permissions,
                ReadExpiry(root));
        }
        catch (Exception exception) when (exception is FormatException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    public static ClaimsPrincipal CreatePrincipal(
        ParsedAccessToken token,
        string accessToken,
        string? refreshToken,
        DateTimeOffset expiresAt)
    {
        var claims = new List<Claim>
        {
            new(TravelHubClaims.Subject, token.Subject ?? string.Empty),
            new(TravelHubClaims.Name, token.Name ?? string.Empty),
            new(TravelHubClaims.Scope, token.Scope ?? string.Empty),
            new(TravelHubClaims.AccessToken, accessToken),
            new(TravelHubClaims.TokenExpiresAt, expiresAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture)),
        };

        if (token.TenantId is { } tenantId)
        {
            claims.Add(new Claim(TravelHubClaims.TenantId, tenantId.ToString()));
        }

        if (token.GsaId is { } gsaId)
        {
            claims.Add(new Claim(TravelHubClaims.GsaId, gsaId.ToString()));
        }

        if (!string.IsNullOrWhiteSpace(refreshToken))
        {
            claims.Add(new Claim(TravelHubClaims.RefreshToken, refreshToken));
        }

        claims.AddRange(token.Permissions.Select(permission => new Claim(TravelHubClaims.Permission, permission)));

        var identity = new ClaimsIdentity(claims, "TravelHubCookie");
        return new ClaimsPrincipal(identity);
    }

    private static string? ReadString(JsonElement root, string name) =>
        root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static Guid? ReadGuid(JsonElement root, string name) =>
        Guid.TryParse(ReadString(root, name), out var value) ? value : null;

    private static DateTimeOffset ReadExpiry(JsonElement root)
    {
        if (root.TryGetProperty("exp", out var expiry) && expiry.TryGetInt64(out var seconds))
        {
            return DateTimeOffset.FromUnixTimeSeconds(seconds);
        }

        return DateTimeOffset.UtcNow.AddMinutes(5);
    }
}

public static class TravelHubClaims
{
    public const string Subject = "sub";
    public const string Name = "name";
    public const string TenantId = "tenant_id";
    public const string GsaId = "gsa_id";
    public const string Scope = "scope";
    public const string Permission = "permission";

    public const string AccessToken = "th_access_token";
    public const string RefreshToken = "th_refresh_token";
    public const string TokenExpiresAt = "th_token_expires_at";

    public static string? GetSubject(this ClaimsPrincipal principal) =>
        principal.FindFirst(Subject)?.Value;

    public static string? GetName(this ClaimsPrincipal principal) =>
        principal.FindFirst(Name)?.Value;

    public static Guid? GetTenantId(this ClaimsPrincipal principal) =>
        ReadGuid(principal, TenantId);

    public static Guid? GetGsaId(this ClaimsPrincipal principal) =>
        ReadGuid(principal, GsaId);

    public static bool HasPermission(this ClaimsPrincipal principal, string permission) =>
        principal.HasClaim(Permission, permission);

    public static bool IsPlatformOperator(this ClaimsPrincipal principal) =>
        principal.HasPermission(BuildingBlocks.Security.Permissions.PlatformManageGsas);

    private static Guid? ReadGuid(ClaimsPrincipal principal, string claimType) =>
        Guid.TryParse(principal.FindFirst(claimType)?.Value, out var value) ? value : null;
}
