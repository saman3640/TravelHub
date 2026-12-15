namespace BuildingBlocks.Contracts;

/// <summary>
/// Published by Wallet after a payment succeeds. Reservation consumes it and confirms
/// the reservation whose code is in <see cref="Reference"/>. The event is a versioned
/// contract: add a new type instead of changing this one in a breaking way.
/// </summary>
public sealed record PaymentCompletedIntegrationEvent(
    Guid EventId,
    Guid PaymentId,
    Guid TenantId,
    decimal Amount,
    string Currency,
    string? Reference,
    string ProviderReference,
    DateTimeOffset OccurredOn) : IIntegrationEvent
{
    public string Source => "wallet";
}
