using TravelHub.Wallet.Domain.Entities;
using PaymentAggregate = TravelHub.Wallet.Domain.Aggregates.Payment;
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

public sealed record PaymentAttemptView(
    Guid Id,
    int Number,
    bool Succeeded,
    string? Detail,
    string? ProviderReference,
    DateTimeOffset AttemptedAt)
{
    public static PaymentAttemptView From(PaymentAttempt attempt) => new(
        attempt.Id.Value,
        attempt.Number,
        attempt.Succeeded,
        attempt.Detail,
        attempt.ProviderReference,
        attempt.AttemptedAt);
}

public sealed record PaymentView(
    Guid Id,
    Guid TenantId,
    decimal Amount,
    string Currency,
    string? Reference,
    string Provider,
    string Status,
    string? ProviderReference,
    string? FailureReason,
    IReadOnlyList<PaymentAttemptView> Attempts)
{
    public static PaymentView From(PaymentAggregate payment) => new(
        payment.Id.Value,
        payment.TenantId,
        payment.Amount.Amount,
        payment.Amount.Currency.Code,
        payment.Reference,
        payment.Provider.ToString(),
        payment.Status.ToString(),
        payment.ProviderReference,
        payment.FailureReason,
        payment.Attempts.Select(PaymentAttemptView.From).ToList());
}
