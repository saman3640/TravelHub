using BuildingBlocks.Domain.Primitives;
using BuildingBlocks.Domain.ValueObjects;
using TravelHub.Reservation.Domain.Ids;

namespace TravelHub.Reservation.Domain.Events;

public sealed record ReservationRequested(
    ReservationId ReservationId,
    Guid TenantId,
    string Code,
    Money TotalPrice,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record ReservationConfirmed(
    ReservationId ReservationId,
    Guid TenantId,
    string ProviderReference,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record ReservationFailed(
    ReservationId ReservationId,
    Guid TenantId,
    string Reason,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record ReservationCancelled(
    ReservationId ReservationId,
    Guid TenantId,
    string Reason,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);
