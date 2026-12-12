using BuildingBlocks.Domain.Primitives;
using TravelHub.Organization.Domain.Ids;

namespace TravelHub.Organization.Domain.Events;

// Domain events: facts inside this bounded context. They are translated to
// integration events later (Phase 8). Never publish them on the message bus directly.

public sealed record TenantCreated(
    TenantId TenantId,
    GsaId GsaId,
    string Code,
    string Name,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record TenantActivated(
    TenantId TenantId,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record TenantSuspended(
    TenantId TenantId,
    string Reason,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);
