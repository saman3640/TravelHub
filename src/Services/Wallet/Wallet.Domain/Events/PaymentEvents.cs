using BuildingBlocks.Domain.Primitives;
using BuildingBlocks.Domain.ValueObjects;
using TravelHub.Wallet.Domain.Enums;
using TravelHub.Wallet.Domain.Ids;

namespace TravelHub.Wallet.Domain.Events;

public sealed record PaymentSucceeded(
    PaymentId PaymentId,
    Guid TenantId,
    Money Amount,
    string ProviderReference,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record PaymentFailed(
    PaymentId PaymentId,
    Guid TenantId,
    Money Amount,
    string Reason,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);
