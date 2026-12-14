using System.Text.Json.Serialization;

namespace Identity.Api.Contracts;

// OAuth 2.0 uses snake_case in the body. The token request and response are a
// public contract, so the names are pinned, not derived from C# casing.

public sealed record TokenResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("token_type")] string TokenType,
    [property: JsonPropertyName("expires_in")] int ExpiresIn,
    [property: JsonPropertyName("refresh_token")] string? RefreshToken,
    [property: JsonPropertyName("scope")] string Scope);

public sealed record TokenErrorResponse(
    [property: JsonPropertyName("error")] string Error,
    [property: JsonPropertyName("error_description")] string ErrorDescription);

public sealed record CurrentIdentityResponse(
    [property: JsonPropertyName("subject")] string? Subject,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("tenant_id")] Guid? TenantId,
    [property: JsonPropertyName("gsa_id")] Guid? GsaId,
    [property: JsonPropertyName("scope")] string? Scope,
    [property: JsonPropertyName("permissions")] IReadOnlyList<string> Permissions);
