using BuildingBlocks.Domain.Primitives;
using BuildingBlocks.Domain.ValueObjects;
using TravelHub.Wallet.Domain.Enums;
using TravelHub.Wallet.Domain.Ids;

namespace TravelHub.Wallet.Domain.Entities;

/// <summary>
/// One line of the ledger. It is append-only by design: there is no setter and no
/// method that changes it. A correction is a new compensating entry, never an edit.
/// </summary>
public sealed class LedgerEntry : Entity<LedgerEntryId>
{
    // Required by EF Core materialization.
    private LedgerEntry()
    {
        Amount = null!;
    }

    internal LedgerEntry(
        LedgerEntryId id,
        WalletAccount account,
        LedgerEntryType type,
        Money amount,
        string reference,
        DateTimeOffset createdAt)
        : base(id)
    {
        Account = account;
        Type = type;
        Amount = amount;
        Reference = reference;
        CreatedAt = createdAt;
    }

    public WalletAccount Account { get; }

    public LedgerEntryType Type { get; }

    public Money Amount { get; private set; }

    /// <summary>Business reference, for example "deposit:9f1c" or "reservation:2b7a".</summary>
    public string Reference { get; } = string.Empty;

    public DateTimeOffset CreatedAt { get; }

    public bool IsDebit => Type == LedgerEntryType.Debit;

    public bool IsCredit => Type == LedgerEntryType.Credit;
}
