using BuildingBlocks.Domain.Primitives;
using BuildingBlocks.Domain.ValueObjects;
using TravelHub.Wallet.Domain.Ids;

namespace TravelHub.Wallet.Domain.Events;

public sealed record WalletCreated(
    WalletId WalletId,
    Guid OwnerId,
    string CurrencyCode,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record FundsDeposited(
    WalletId WalletId,
    Money Amount,
    string Reference,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record FundsHeld(
    WalletId WalletId,
    Money Amount,
    string Reference,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record HoldReleased(
    WalletId WalletId,
    Money Amount,
    string Reference,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

/// <summary>
/// Money left this wallet. The receiving wallet is credited in Phase 6 (payment) and
/// Phase 8 (messaging): one aggregate is one transaction boundary.
/// </summary>
public sealed record FundsTransferred(
    WalletId WalletId,
    WalletId DestinationWalletId,
    Money Amount,
    string Reference,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);
