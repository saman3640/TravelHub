using System.Text.Json.Serialization;

namespace Admin.Web.Models;

// Shapes the Admin client reads from the APIs through the Gateway. They mirror the
// JSON contracts; the client never references service Domain or Infrastructure types.

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
}

public sealed record GsaView(Guid Id, string Name, string Code, bool IsActive);

public sealed record OrganizationUserView(Guid Id, string Email, string DisplayName, bool IsActive);

public sealed record TenantView(
    Guid Id,
    Guid GsaId,
    string Code,
    string Name,
    string Status,
    string Email,
    string Phone,
    string Address,
    IReadOnlyList<OrganizationUserView> Users);

public sealed record ReservationItemView(
    Guid Id,
    string Description,
    DateTimeOffset Start,
    DateTimeOffset End,
    decimal Amount,
    string Currency);

public sealed record ReservationView(
    Guid Id,
    Guid TenantId,
    string Code,
    string CustomerEmail,
    string Status,
    decimal TotalAmount,
    string Currency,
    string? ProviderReference,
    string? FailureReason,
    IReadOnlyList<ReservationItemView> Items);

public sealed record LedgerEntryView(
    Guid Id,
    string Account,
    string Type,
    decimal Amount,
    string Currency,
    string Reference,
    DateTimeOffset CreatedAt);

public sealed record WalletView(
    Guid Id,
    Guid OwnerId,
    string OwnerType,
    string Currency,
    decimal Available,
    decimal Held,
    decimal Total,
    IReadOnlyList<LedgerEntryView> Entries);

public sealed record PaymentAttemptView(
    Guid Id,
    int Number,
    bool Succeeded,
    string? Detail,
    string? ProviderReference,
    DateTimeOffset AttemptedAt);

public sealed record PaymentView(
    Guid Id,
    Guid TenantId,
    decimal Amount,
    string Currency,
    string? Reference,
    string Provider,
    string Status,
    string? ProviderReference,
    string? FailureReason,
    IReadOnlyList<PaymentAttemptView> Attempts);

public sealed record CurrentIdentityResponse(
    [property: JsonPropertyName("subject")] string? Subject,
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("tenant_id")] Guid? TenantId,
    [property: JsonPropertyName("gsa_id")] Guid? GsaId,
    [property: JsonPropertyName("scope")] string? Scope,
    [property: JsonPropertyName("permissions")] IReadOnlyList<string> Permissions);

public sealed record TokenResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("token_type")] string TokenType,
    [property: JsonPropertyName("expires_in")] int ExpiresIn,
    [property: JsonPropertyName("refresh_token")] string? RefreshToken,
    [property: JsonPropertyName("scope")] string Scope);

public sealed record DocumentResponse(Guid Id, string Key, string Url, int ExpiresInSeconds);
