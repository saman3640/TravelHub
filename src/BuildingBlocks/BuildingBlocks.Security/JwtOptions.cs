using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace BuildingBlocks.Security;

/// <summary>
/// The token contract: who signs, who accepts, and how long a token lives.
/// The key comes from configuration. A real deployment reads it from a secret store.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Authentication";

    public string Issuer { get; set; } = "travelhub.identity";

    public string Audience { get; set; } = "travelhub.api";

    /// <summary>HMAC key. It must be at least 32 bytes, or startup fails.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 7;

    public SymmetricSecurityKey CreateSigningKey()
    {
        if (Encoding.UTF8.GetByteCount(SigningKey) < 32)
        {
            throw new InvalidOperationException(
                $"'{SectionName}:SigningKey' must be at least 32 bytes. Set it in configuration.");
        }

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey));
    }

    public TokenValidationParameters CreateValidationParameters() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = Issuer,
        ValidateAudience = true,
        ValidAudience = Audience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = CreateSigningKey(),
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = TravelHubClaims.Name,
        RoleClaimType = "role",
    };
}
