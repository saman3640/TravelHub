namespace TravelHub.Wallet.Domain.Enums;

/// <summary>Every wallet belongs to exactly one level of the organization tree.</summary>
public enum WalletOwnerType
{
    Gsa = 0,
    Tenant = 1,
}

/// <summary>Accounts inside one wallet. Balances are derived from these accounts.</summary>
public enum WalletAccount
{
    /// <summary>The outside world (bank, payment provider). The counter side of a deposit or withdrawal.</summary>
    External = 0,
    Available = 1,
    Held = 2,
}

public enum LedgerEntryType
{
    Debit = 0,
    Credit = 1,
}
