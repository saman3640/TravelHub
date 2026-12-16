using System.Globalization;
using System.Text;
using System.Text.Json;
using Admin.Web.Security;

namespace Admin.UnitTests;

/// <summary>
/// The Admin app copies token claims into an encrypted cookie. These tests lock the
/// mapping so a token change cannot silently hide or show a menu item.
/// </summary>
public sealed class JwtClaimsReaderTests
{
    private static readonly Guid TenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid GsaId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly string[] AgentPermissions = ["tenant.read", "reservation.read"];

    [Fact]
    public void Given_a_tenant_token_When_it_is_read_Then_claims_and_permissions_are_mapped()
    {
        var expires = DateTimeOffset.UtcNow.AddMinutes(15);
        var token = CreateToken(new
        {
            sub = "user-1",
            name = "Tenant Agent",
            tenant_id = TenantId,
            scope = "tenant",
            exp = expires.ToUnixTimeSeconds(),
            permission = AgentPermissions,
        });

        var parsed = JwtClaimsReader.TryRead(token);

        Assert.NotNull(parsed);
        Assert.Equal("user-1", parsed!.Subject);
        Assert.Equal("Tenant Agent", parsed.Name);
        Assert.Equal(TenantId, parsed.TenantId);
        Assert.Null(parsed.GsaId);
        Assert.Equal("tenant", parsed.Scope);
        Assert.Equal(["tenant.read", "reservation.read"], parsed.Permissions);
        Assert.Equal(expires.ToUnixTimeSeconds(), parsed.ExpiresAt.ToUnixTimeSeconds());
    }

    [Fact]
    public void Given_a_token_with_one_permission_string_When_it_is_read_Then_the_list_has_one_item()
    {
        var token = CreateToken(new
        {
            sub = "user-2",
            gsa_id = GsaId,
            permission = "gsa.manage_tenants",
        });

        var parsed = JwtClaimsReader.TryRead(token);

        Assert.NotNull(parsed);
        Assert.Equal(GsaId, parsed!.GsaId);
        Assert.Equal(["gsa.manage_tenants"], parsed.Permissions);
    }

    [Fact]
    public void Given_a_malformed_token_When_it_is_read_Then_it_returns_null()
    {
        Assert.Null(JwtClaimsReader.TryRead(null));
        Assert.Null(JwtClaimsReader.TryRead(string.Empty));
        Assert.Null(JwtClaimsReader.TryRead("not-a-jwt"));
        Assert.Null(JwtClaimsReader.TryRead("a.b.c"));
    }

    [Fact]
    public void Given_a_tenant_token_When_the_principal_is_built_Then_tokens_and_permissions_are_claims()
    {
        var expires = DateTimeOffset.UtcNow.AddMinutes(15).ToUnixTimeSeconds();
        var token = CreateToken(new
        {
            sub = "user-1",
            name = "Tenant Agent",
            tenant_id = TenantId,
            scope = "tenant",
            exp = expires,
            permission = AgentPermissions,
        });

        var parsed = JwtClaimsReader.TryRead(token)!;
        var principal = JwtClaimsReader.CreatePrincipal(
            parsed,
            accessToken: token,
            refreshToken: "refresh-1",
            expiresAt: DateTimeOffset.FromUnixTimeSeconds(expires));

        Assert.Equal(token, principal.FindFirst(TravelHubClaims.AccessToken)?.Value);
        Assert.Equal("refresh-1", principal.FindFirst(TravelHubClaims.RefreshToken)?.Value);
        Assert.Equal(expires.ToString(CultureInfo.InvariantCulture), principal.FindFirst(TravelHubClaims.TokenExpiresAt)?.Value);
        Assert.Equal(2, principal.FindAll(TravelHubClaims.Permission).Count());
        Assert.True(principal.HasPermission("reservation.read"));
        Assert.False(principal.HasPermission("platform.manage_gsas"));
        Assert.False(principal.IsPlatformOperator());
    }

    private static string CreateToken(object payload)
    {
        var header = Base64Url(Encoding.UTF8.GetBytes("""{"alg":"none","typ":"JWT"}"""));
        var body = Base64Url(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(payload)));
        return $"{header}.{body}.signature";
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
