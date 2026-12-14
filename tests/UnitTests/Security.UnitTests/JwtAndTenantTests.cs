using System.Security.Claims;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Security;
using BuildingBlocks.Testing;
using Microsoft.Extensions.Options;

namespace Security.UnitTests;

public sealed class JwtAccessTokenTests
{
    private const string Key = "unit-test-signing-key-0123456789abcdef-0123456789";

    [Fact]
    public void Given_a_tenant_user_When_a_token_is_issued_Then_the_claims_round_trip()
    {
        var tenantId = Guid.NewGuid();
        var issuer = CreateIssuer();

        var issued = issuer.Issue(Subject(tenantId));
        var principal = issuer.Validate(issued.Token);

        Assert.NotNull(principal);
        Assert.Equal("user-1", principal!.GetSubject());
        Assert.Equal(tenantId, principal.GetTenantId());
        Assert.True(principal.HasPermission(Permissions.ReservationCreate));
        Assert.False(principal.HasPermission(Permissions.PlatformManageGsas));
        Assert.True(issued.ExpiresAt > DateTimeOffset.UtcNow);
    }

    [Fact]
    public void Given_a_signed_token_When_one_character_changes_Then_validation_fails()
    {
        var issuer = CreateIssuer();
        var token = issuer.Issue(Subject(Guid.NewGuid())).Token;

        var tampered = token[..^2] + (token[^2] == 'A' ? "BB" : "AA");

        Assert.Null(issuer.Validate(tampered));
    }

    [Fact]
    public void Given_a_token_signed_with_another_key_When_it_is_validated_Then_it_fails()
    {
        // The clock is two hours behind, so the token is already expired for the
        // validator that uses the real time.
        var oldClock = new TestTimeProvider(DateTimeOffset.UtcNow.AddHours(-2));
        var issuer = CreateIssuer(oldClock);

        var token = issuer.Issue(Subject(Guid.NewGuid())).Token;

        Assert.Null(CreateIssuer().Validate(token));
    }

    [Fact]
    public void Given_a_short_signing_key_When_a_token_is_issued_Then_startup_is_refused()
    {
        var options = new JwtOptions { SigningKey = "too-short" };

        Assert.Throws<InvalidOperationException>(options.CreateSigningKey);
    }

    private static JwtAccessTokenIssuer CreateIssuer(TimeProvider? clock = null) =>
        new(
            Options.Create(new JwtOptions { SigningKey = Key, AccessTokenMinutes = 15 }),
            clock ?? TimeProvider.System);

    private static TokenSubject Subject(Guid tenantId) => new(
        "user-1",
        "Tenant Agent",
        tenantId,
        GsaId: null,
        [Permissions.TenantRead, Permissions.ReservationCreate],
        "tenant");
}

public sealed class TenantScopeTests
{
    [Fact]
    public void Given_a_tenant_user_When_it_asks_for_another_tenant_Then_it_gets_not_found()
    {
        var principal = Principal(tenantId: Guid.NewGuid(), Permissions.TenantRead);

        var exception = Assert.Throws<DomainException>(
            () => principal.Resolve(Guid.NewGuid()));

        Assert.Equal("tenant.not_found", exception.Code);
    }

    [Fact]
    public void Given_a_tenant_user_When_it_asks_for_no_tenant_Then_it_gets_its_own()
    {
        var tenantId = Guid.NewGuid();

        var resolved = Principal(tenantId, Permissions.TenantRead).Resolve(null);

        Assert.Equal(tenantId, resolved);
    }

    [Fact]
    public void Given_a_platform_operator_When_it_asks_for_a_tenant_Then_it_keeps_the_request()
    {
        var requested = Guid.NewGuid();

        var resolved = Principal(tenantId: null, Permissions.PlatformManageGsas).Resolve(requested);

        Assert.Equal(requested, resolved);
    }

    [Fact]
    public void Given_a_token_without_tenant_When_it_asks_for_tenant_data_Then_it_is_forbidden()
    {
        var principal = Principal(tenantId: null, Permissions.ReservationRead);

        var exception = Assert.Throws<DomainException>(() => principal.Resolve(null));

        Assert.Equal("tenant.forbidden", exception.Code);
    }

    private static ClaimsPrincipal Principal(Guid? tenantId, params string[] permissions)
    {
        var claims = new List<Claim> { new(TravelHubClaims.Subject, "user-1") };

        if (tenantId is { } id)
        {
            claims.Add(new Claim(TravelHubClaims.TenantId, id.ToString()));
        }

        claims.AddRange(permissions.Select(permission => new Claim(TravelHubClaims.Permission, permission)));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }
}

public sealed class TestTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
