using System.Security.Claims;
using System.Text.Encodings.Web;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// A real authorization pipeline with a fake identity. It exercises the same policies
/// and the same tenant isolation as production; only the signature check is replaced.
/// A test sets the claims with headers:
///   X-Test-Tenant, X-Test-Permissions (comma separated), X-Test-Anonymous.
/// Without headers the caller is a platform operator with every permission, which is
/// why the older tests did not change.
/// </summary>
public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers.ContainsKey("X-Test-Anonymous"))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var requested = Request.Headers["X-Test-Permissions"].ToString();
        var permissions = string.IsNullOrWhiteSpace(requested)
            ? Permissions.All
            : requested.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var claims = new List<Claim>
        {
            new(TravelHubClaims.Subject, "test-user"),
            new(TravelHubClaims.Name, "Test User"),
            new(TravelHubClaims.Scope, "test"),
        };

        if (Guid.TryParse(Request.Headers["X-Test-Tenant"], out var tenantId))
        {
            claims.Add(new Claim(TravelHubClaims.TenantId, tenantId.ToString()));
        }

        claims.AddRange(permissions.Select(permission => new Claim(TravelHubClaims.Permission, permission)));

        var identity = new ClaimsIdentity(claims, SchemeName);

        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}

public static class TestAuthenticationExtensions
{
    /// <summary>Replaces the default scheme so no test needs a signed token.</summary>
    public static IServiceCollection UseTestAuthentication(this IServiceCollection services)
    {
        services
            .AddAuthentication(TestAuthHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });

        services.Configure<AuthenticationOptions>(options =>
        {
            options.DefaultScheme = TestAuthHandler.SchemeName;
            options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
            options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
            options.DefaultForbidScheme = TestAuthHandler.SchemeName;
        });

        return services;
    }

    public static HttpRequestMessage WithIdentity(
        this HttpRequestMessage request,
        Guid? tenantId,
        params string[] permissions)
    {
        if (tenantId is { } id)
        {
            request.Headers.Add("X-Test-Tenant", id.ToString());
        }

        if (permissions.Length > 0)
        {
            request.Headers.Add("X-Test-Permissions", string.Join(',', permissions));
        }

        return request;
    }
}
