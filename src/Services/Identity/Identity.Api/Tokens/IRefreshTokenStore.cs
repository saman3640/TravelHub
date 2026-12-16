namespace Identity.Api.Tokens;

public interface IRefreshTokenStore
{
    /// <summary>A refresh token is valid once. Consuming it also removes it.</summary>
    string Create(Guid userId, out DateTimeOffset expiresAt);

    bool TryConsume(string token, out Guid userId);
}
