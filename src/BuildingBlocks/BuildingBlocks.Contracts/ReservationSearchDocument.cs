namespace BuildingBlocks.Contracts;

/// <summary>Read model stored in the search index. Search is not the source of truth.</summary>
public sealed record ReservationSearchDocument(
    Guid Id,
    Guid TenantId,
    string Code,
    string CustomerEmail,
    string Status,
    decimal TotalAmount,
    string Currency);
