using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BuildingBlocks.Security;

/// <summary>Who the token is about. The user or the service, never the password.</summary>
public sealed record TokenSubject(
    string Subject,
    string Name,
    Guid? TenantId,
    Guid? GsaId,
    IReadOnlyCollection<string> Permissions,
    string Scope);

public sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAt);

public interface IAccessTokenIssuer
{
    IssuedAccessToken Issue(TokenSubject subject);

    /// <summary>Used by tests and by a service that must inspect a token itself.</summary>
    ClaimsPrincipal? Validate(string token);
}

public sealed class JwtAccessTokenIssuer(IOptions<JwtOptions> options, TimeProvider clock) : IAccessTokenIssuer
{
    // Keep "sub", "tenant_id" and "permission" unchanged. The default handler
    // rewrites them to long WS-Federation names, and every claim lookup would fail.
    private readonly JwtSecurityTokenHandler _handler = new() { MapInboundClaims = false };

    public IssuedAccessToken Issue(TokenSubject subject)
    {
        ArgumentNullException.ThrowIfNull(subject);

        var settings = options.Value;
        var now = clock.GetUtcNow();
        var expires = now.AddMinutes(settings.AccessTokenMinutes);

        var claims = new List<Claim>
        {
            new(TravelHubClaims.Subject, subject.Subject),
            new(TravelHubClaims.Name, subject.Name),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(TravelHubClaims.Scope, subject.Scope),
        };

        if (subject.TenantId is { } tenantId)
        {
            claims.Add(new Claim(TravelHubClaims.TenantId, tenantId.ToString()));
        }

        if (subject.GsaId is { } gsaId)
        {
            claims.Add(new Claim(TravelHubClaims.GsaId, gsaId.ToString()));
        }

        // One claim per permission. A JSON array would arrive as a single claim and
        // HasClaim would fail, so the array is not used here.
        claims.AddRange(subject.Permissions.Select(permission => new Claim(TravelHubClaims.Permission, permission)));

        var token = new JwtSecurityToken(
            settings.Issuer,
            settings.Audience,
            claims,
            notBefore: now.UtcDateTime,
            expires: expires.UtcDateTime,
            signingCredentials: new SigningCredentials(settings.CreateSigningKey(), SecurityAlgorithms.HmacSha256));

        return new IssuedAccessToken(_handler.WriteToken(token), expires);
    }

    public ClaimsPrincipal? Validate(string token)
    {
        try
        {
            return _handler.ValidateToken(
                token,
                options.Value.CreateValidationParameters(),
                out _);
        }
        catch (SecurityTokenException)
        {
            return null;
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
