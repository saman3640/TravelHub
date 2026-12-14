using TravelHub.Wallet.Domain.Entities;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;

namespace Wallet.Application.Views;

public sealed record LedgerEntryView(
    Guid Id,
    string Account,
    string Type,
    decimal Amount,
    string Currency,
    string Reference,
    DateTimeOffset CreatedAt)
{
    public static LedgerEntryView From(LedgerEntry entry) => new(
        entry.Id.Value,
        entry.Account.ToString(),
        entry.Type.ToString(),
        entry.Amount.Amount,
        entry.Amount.Currency.Code,
        entry.Reference,
        entry.CreatedAt);
}

public sealed record WalletView(
    Guid Id,
    Guid OwnerId,
    string OwnerType,
    string Currency,
    decimal Available,
    decimal Held,
    decimal Total,
    IReadOnlyList<LedgerEntryView> Entries)
{
    public static WalletView From(WalletAggregate wallet) => new(
        wallet.Id.Value,
        wallet.OwnerId,
        wallet.OwnerType.ToString(),
        wallet.Currency.Code,
        wallet.Available.Amount,
        wallet.Held.Amount,
        wallet.Total.Amount,
        wallet.Entries.Select(LedgerEntryView.From).ToList());
}
