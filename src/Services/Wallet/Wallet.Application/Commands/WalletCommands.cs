using BuildingBlocks.Application.Messaging;
using TravelHub.Wallet.Domain.Enums;
using Wallet.Application.Views;

namespace Wallet.Application.Commands;

public sealed record CreateWalletCommand(Guid OwnerId, WalletOwnerType OwnerType, string Currency)
    : ICommand<WalletView>;

/// <summary>
/// IdempotencyKey comes from the Idempotency-Key header. A retry with the same key
/// returns the first answer and does not move money twice.
/// </summary>
public sealed record DepositFundsCommand(
    Guid WalletId,
    decimal Amount,
    string Currency,
    string Reference,
    string? IdempotencyKey = null) : ICommand<WalletView>;

public sealed record HoldFundsCommand(Guid WalletId, decimal Amount, string Currency, string Reference)
    : ICommand<WalletView>;

public sealed record ReleaseFundsCommand(Guid WalletId, decimal Amount, string Currency, string Reference)
    : ICommand<WalletView>;

public sealed record WithdrawFundsCommand(
    Guid WalletId,
    decimal Amount,
    string Currency,
    string Reference,
    string? IdempotencyKey = null) : ICommand<WalletView>;

public sealed record TransferFundsCommand(
    Guid WalletId,
    Guid DestinationWalletId,
    decimal Amount,
    string Currency,
    string Reference,
    string? IdempotencyKey = null) : ICommand<WalletView>;

public sealed record ReverseDepositCommand(
    Guid WalletId,
    string Reference,
    string? IdempotencyKey = null) : ICommand<WalletView>;

public sealed record CreatePaymentCommand(
    Guid TenantId,
    decimal Amount,
    string Currency,
    string? Reference = null,
    string? IdempotencyKey = null,
    PaymentProviderKind Provider = PaymentProviderKind.Simulated) : ICommand<PaymentView>;
