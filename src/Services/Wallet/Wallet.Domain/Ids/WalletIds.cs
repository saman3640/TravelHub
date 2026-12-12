namespace TravelHub.Wallet.Domain.Ids;

public readonly record struct WalletId(Guid Value)
{
    public static WalletId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}

public readonly record struct LedgerEntryId(Guid Value)
{
    public static LedgerEntryId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
