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
/// Money left this wallet. The receiving wallet is credited by ReceiveTransfer in the
/// same transaction; a cross-service transfer needs the outbox in Phase 8.
/// </summary>
public sealed record FundsTransferred(
    WalletId WalletId,
    WalletId DestinationWalletId,
    Money Amount,
    string Reference,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record FundsReceived(
    WalletId WalletId,
    Money Amount,
    string Reference,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record FundsWithdrawn(
    WalletId WalletId,
    Money Amount,
    string Reference,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);

public sealed record DepositReversed(
    WalletId WalletId,
    Money Amount,
    string OriginalReference,
    DateTimeOffset OccurredOn) : DomainEvent(OccurredOn);
