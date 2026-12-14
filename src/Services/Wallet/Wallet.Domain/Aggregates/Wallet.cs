using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.Primitives;
using BuildingBlocks.Domain.ValueObjects;
using TravelHub.Wallet.Domain.Entities;
using TravelHub.Wallet.Domain.Enums;
using TravelHub.Wallet.Domain.Events;
using TravelHub.Wallet.Domain.Ids;

namespace TravelHub.Wallet.Domain.Aggregates;

/// <summary>
/// Balance plus ledger of one organization. Every change writes a balanced pair of
/// entries (double-entry): the total debits of a reference equal its total credits.
/// </summary>
public sealed class Wallet : AggregateRoot<WalletId>
{
    private readonly List<LedgerEntry> _entries = [];

    private Wallet()
    {
    }

    private Wallet(WalletId id, Guid ownerId, WalletOwnerType ownerType, Currency currency)
        : base(id)
    {
        OwnerId = ownerId;
        OwnerType = ownerType;
        Currency = currency;
        Available = Money.Zero(currency);
        Held = Money.Zero(currency);
    }

    public Guid OwnerId { get; private set; }

    public WalletOwnerType OwnerType { get; private set; }

    public Currency Currency { get; private set; } = null!;

    public Money Available { get; private set; } = null!;

    public Money Held { get; private set; } = null!;

    public IReadOnlyCollection<LedgerEntry> Entries => _entries.AsReadOnly();

    public Money Total => Available.Add(Held);

    public static Wallet Create(Guid ownerId, WalletOwnerType ownerType, Currency currency, TimeProvider clock)
    {
        if (ownerId == Guid.Empty)
        {
            throw DomainException.Create("wallet.owner_required", "A wallet needs an owner.");
        }

        if (currency is null)
        {
            throw DomainException.Create("wallet.currency_required", "A wallet needs a currency.");
        }

        var wallet = new Wallet(WalletId.New(), ownerId, ownerType, currency);
        wallet.RaiseDomainEvent(new WalletCreated(wallet.Id, ownerId, currency.Code, clock.GetUtcNow()));

        return wallet;
    }

    public void Deposit(Money amount, string? reference, TimeProvider clock)
    {
        EnsurePositive(amount);
        var businessReference = NormalizeReference(reference);

        Available = Available.Add(amount);

        RecordPair(WalletAccount.External, WalletAccount.Available, amount, businessReference, clock);
        RaiseDomainEvent(new FundsDeposited(Id, amount, businessReference, clock.GetUtcNow()));
    }

    /// <summary>Moves money from available to held, for example a pending reservation.</summary>
    public void Hold(Money amount, string? reference, TimeProvider clock)
    {
        EnsurePositive(amount);
        EnsureAvailable(amount);
        var businessReference = NormalizeReference(reference);

        Available = Available.Subtract(amount);
        Held = Held.Add(amount);

        RecordPair(WalletAccount.Available, WalletAccount.Held, amount, businessReference, clock);
        RaiseDomainEvent(new FundsHeld(Id, amount, businessReference, clock.GetUtcNow()));
    }

    public void ReleaseHold(Money amount, string? reference, TimeProvider clock)
    {
        EnsurePositive(amount);

        if (amount.IsGreaterThan(Held))
        {
            throw DomainException.Create(
                "wallet.hold_exceeded",
                "The released amount is larger than the held amount.");
        }

        var businessReference = NormalizeReference(reference);

        Held = Held.Subtract(amount);
        Available = Available.Add(amount);

        RecordPair(WalletAccount.Held, WalletAccount.Available, amount, businessReference, clock);
        RaiseDomainEvent(new HoldReleased(Id, amount, businessReference, clock.GetUtcNow()));
    }

    /// <summary>
    /// Sends money out of this wallet. The credit on the destination wallet happens
    /// through the FundsTransferred event, not inside this aggregate.
    /// </summary>
    public void TransferTo(WalletId destinationWalletId, Money amount, string? reference, TimeProvider clock)
    {
        EnsurePositive(amount);
        EnsureAvailable(amount);

        if (destinationWalletId == Id)
        {
            throw DomainException.Create("wallet.same_wallet", "A wallet cannot transfer to itself.");
        }

        var businessReference = NormalizeReference(reference);

        Available = Available.Subtract(amount);
        _entries.Add(new LedgerEntry(
            LedgerEntryId.New(),
            WalletAccount.Available,
            LedgerEntryType.Debit,
            Copy(amount),
            businessReference,
            clock.GetUtcNow()));
        _entries.Add(new LedgerEntry(
            LedgerEntryId.New(),
            WalletAccount.External,
            LedgerEntryType.Credit,
            Copy(amount),
            businessReference,
            clock.GetUtcNow()));

        RaiseDomainEvent(
            new FundsTransferred(Id, destinationWalletId, amount, businessReference, clock.GetUtcNow()));
    }

    /// <summary>
    /// The other half of a transfer. It is a separate call so the caller can decide the
    /// transaction boundary; the Wallet service calls both sides in one SaveChanges.
    /// </summary>
    public void ReceiveTransfer(Money amount, string? reference, TimeProvider clock)
    {
        EnsurePositive(amount);
        var businessReference = NormalizeReference(reference);

        Available = Available.Add(amount);
        RecordPair(WalletAccount.External, WalletAccount.Available, amount, businessReference, clock);
        RaiseDomainEvent(new FundsReceived(Id, amount, businessReference, clock.GetUtcNow()));
    }

    /// <summary>Money leaves the platform, for example a payout to a bank account.</summary>
    public void Withdraw(Money amount, string? reference, TimeProvider clock)
    {
        EnsurePositive(amount);
        EnsureAvailable(amount);
        var businessReference = NormalizeReference(reference);

        Available = Available.Subtract(amount);
        RecordPair(WalletAccount.Available, WalletAccount.External, amount, businessReference, clock);
        RaiseDomainEvent(new FundsWithdrawn(Id, amount, businessReference, clock.GetUtcNow()));
    }

    /// <summary>
    /// Undoes one deposit with a new pair of entries. Nothing is deleted: the ledger
    /// keeps both the original and the reversal, so an auditor can follow the story.
    /// </summary>
    public void ReverseDeposit(string? reference, TimeProvider clock)
    {
        var originalReference = NormalizeReference(reference);
        var reversalReference = "reversal:" + originalReference;

        // A deposit debits External and credits Available, so its amount is the
        // debit line on the external account.
        var deposited = _entries
            .Where(entry => entry.Reference == originalReference
                && entry.Account == WalletAccount.External
                && entry.Type == LedgerEntryType.Debit)
            .ToList();

        if (deposited.Count == 0)
        {
            throw DomainException.Create(
                "wallet.reference_not_found",
                $"No deposit with reference '{originalReference}' exists in this wallet.");
        }

        if (_entries.Any(entry => entry.Reference == reversalReference))
        {
            throw DomainException.Create(
                "wallet.already_reversed",
                $"The deposit '{originalReference}' was already reversed.");
        }

        var amount = deposited.Aggregate(Money.Zero(Currency), (total, entry) => total.Add(entry.Amount));

        // The money may already be spent or held; then a reversal would create a
        // negative balance and must fail.
        EnsureAvailable(amount);

        Available = Available.Subtract(amount);
        RecordPair(WalletAccount.Available, WalletAccount.External, amount, reversalReference, clock);
        RaiseDomainEvent(new DepositReversed(Id, amount, originalReference, clock.GetUtcNow()));
    }

    private void RecordPair(
        WalletAccount debitAccount,
        WalletAccount creditAccount,
        Money amount,
        string reference,
        TimeProvider clock)
    {
        var now = clock.GetUtcNow();

        _entries.Add(new LedgerEntry(
            LedgerEntryId.New(), debitAccount, LedgerEntryType.Debit, Copy(amount), reference, now));
        _entries.Add(new LedgerEntry(
            LedgerEntryId.New(), creditAccount, LedgerEntryType.Credit, Copy(amount), reference, now));
    }

    /// <summary>
    /// Each ledger line owns its amount. Sharing one Money instance between two entries
    /// makes an ORM treat the second one as the same object, which loses its columns.
    /// </summary>
    private static Money Copy(Money amount) => Money.Of(amount.Amount, amount.Currency);

    private void EnsurePositive(Money amount)
    {
        if (amount is null)
        {
            throw DomainException.Create("wallet.amount_required", "An amount is required.");
        }

        if (!amount.IsPositive)
        {
            throw DomainException.Create("wallet.amount_not_positive", "The amount must be positive.");
        }

        if (!amount.Currency.Equals(Currency))
        {
            throw DomainException.Create(
                "wallet.currency_mismatch",
                $"The wallet holds {Currency.Code}, not {amount.Currency.Code}.");
        }
    }

    private void EnsureAvailable(Money amount)
    {
        if (amount.IsGreaterThan(Available))
        {
            throw DomainException.Create(
                "wallet.insufficient_funds",
                $"Available balance {Available} is less than {amount}.");
        }
    }

    private static string NormalizeReference(string? reference)
    {
        var normalized = reference?.Trim();

        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > 128)
        {
            throw DomainException.Create(
                "wallet.reference_required",
                "Every wallet operation needs a business reference (max 128 characters).");
        }

        return normalized;
    }
}
