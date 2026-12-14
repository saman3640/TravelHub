using System.Collections.Concurrent;
using System.Security.Cryptography;
using BuildingBlocks.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Api.Tokens;

public interface IRefreshTokenStore
{
    /// <summary>A refresh token is valid once. Consuming it also removes it.</summary>
    string Create(Guid userId, out DateTimeOffset expiresAt);

    bool TryConsume(string token, out Guid userId);
}

/// <summary>
/// Refresh tokens live in memory and are single use: a successful refresh returns a new
/// one. A restart signs everybody out. A clustered deployment needs a shared store;
/// the interface is here so that change stays inside this class.
/// </summary>
public sealed class InMemoryRefreshTokenStore(IOptions<JwtOptions> options, TimeProvider clock) : IRefreshTokenStore
{
    private readonly ConcurrentDictionary<string, Entry> _tokens = new(StringComparer.Ordinal);

    public string Create(Guid userId, out DateTimeOffset expiresAt)
    {
        var token = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        expiresAt = clock.GetUtcNow().AddDays(options.Value.RefreshTokenDays);

        _tokens[token] = new Entry(userId, expiresAt);

        return token;
    }

    public bool TryConsume(string token, out Guid userId)
    {
        userId = Guid.Empty;

        if (!_tokens.TryRemove(token, out var entry))
        {
            return false;
        }

        if (entry.ExpiresAt <= clock.GetUtcNow())
        {
            return false;
        }

        userId = entry.UserId;
        return true;
    }

    private sealed record Entry(Guid UserId, DateTimeOffset ExpiresAt);
}
