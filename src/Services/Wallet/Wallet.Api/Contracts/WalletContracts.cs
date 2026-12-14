using System.ComponentModel.DataAnnotations;
using TravelHub.Wallet.Domain.Entities;
using TravelHub.Wallet.Domain.Enums;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;

namespace Wallet.Api.Contracts;

public sealed record CreateWalletRequest(
    [property: Required] Guid OwnerId,
    [property: Required, EnumDataType(typeof(WalletOwnerType))] WalletOwnerType OwnerType,
    [property: Required, StringLength(3, MinimumLength = 3)] string Currency);

public sealed record MovementRequest(
    [property: Range(typeof(decimal), "0.0001", "99999999999999.9999")] decimal Amount,
    [property: Required, StringLength(3, MinimumLength = 3)] string Currency,
    [property: Required, StringLength(128)] string Reference);

public sealed record TransferRequest(
    [property: Required] Guid DestinationWalletId,
    [property: Range(typeof(decimal), "0.0001", "99999999999999.9999")] decimal Amount,
    [property: Required, StringLength(3, MinimumLength = 3)] string Currency,
    [property: Required, StringLength(128)] string Reference);

public sealed record LedgerEntryResponse(
    Guid Id,
    string Account,
    string Type,
    decimal Amount,
    string Currency,
    string Reference,
    DateTimeOffset CreatedAt)
{
    public static LedgerEntryResponse From(LedgerEntry entry) => new(
        entry.Id.Value,
        entry.Account.ToString(),
        entry.Type.ToString(),
        entry.Amount.Amount,
        entry.Amount.Currency.Code,
        entry.Reference,
        entry.CreatedAt);
}

public sealed record WalletResponse(
    Guid Id,
    Guid OwnerId,
    string OwnerType,
    string Currency,
    decimal Available,
    decimal Held,
    decimal Total,
    IReadOnlyList<LedgerEntryResponse> Entries)
{
    public static WalletResponse From(WalletAggregate wallet) => new(
        wallet.Id.Value,
        wallet.OwnerId,
        wallet.OwnerType.ToString(),
        wallet.Currency.Code,
        wallet.Available.Amount,
        wallet.Held.Amount,
        wallet.Total.Amount,
        wallet.Entries.Select(LedgerEntryResponse.From).ToList());
}
