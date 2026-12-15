namespace BuildingBlocks.Contracts;

// Contracts of the Reservation saga. Commands are sent by the saga to workers;
// events come back to the saga. Every message carries ReservationId, which is the
// correlation id of the saga instance.

public sealed record ReservationSubmittedIntegrationEvent(
    Guid EventId,
    Guid ReservationId,
    Guid TenantId,
    string Code,
    decimal Amount,
    string Currency,
    DateTimeOffset OccurredOn) : IIntegrationEvent
{
    public string Source => "reservation";
}

public sealed record ReservationConfirmedIntegrationEvent(
    Guid EventId,
    Guid ReservationId,
    Guid TenantId,
    string ProviderReference,
    DateTimeOffset OccurredOn) : IIntegrationEvent
{
    public string Source => "reservation";
}

public sealed record ReservationFailedIntegrationEvent(
    Guid EventId,
    Guid ReservationId,
    Guid TenantId,
    string Reason,
    DateTimeOffset OccurredOn) : IIntegrationEvent
{
    public string Source => "reservation";
}

public sealed record CheckAvailabilityCommand(Guid ReservationId, Guid TenantId, string Code);

public sealed record AvailabilityCheckedEvent(Guid ReservationId);

public sealed record AvailabilityCheckFailedEvent(Guid ReservationId, string Reason);

public sealed record AuthorizePaymentCommand(
    Guid ReservationId,
    Guid TenantId,
    decimal Amount,
    string Currency,
    string Reference);

public sealed record PaymentAuthorizedEvent(Guid ReservationId, string ProviderReference);

public sealed record PaymentAuthorizationFailedEvent(Guid ReservationId, string Reason);

public sealed record BookSupplierCommand(Guid ReservationId, Guid TenantId, string Code);

public sealed record SupplierBookedEvent(Guid ReservationId, string ProviderReference);

public sealed record SupplierBookingFailedEvent(Guid ReservationId, string Reason);

/// <summary>Compensation command. The wallet consumer must handle it idempotently.</summary>
public sealed record RefundPaymentCommand(Guid ReservationId, Guid TenantId, string Reference, string Reason);

public sealed record PaymentRefundedEvent(Guid ReservationId);

/// <summary>Published by the saga's Schedule when the supplier does not answer in time.</summary>
public sealed record ReservationBookingTimeout(Guid ReservationId);
