using System.ComponentModel.DataAnnotations;
using TravelHub.Wallet.Domain.Enums;
using Wallet.Application.Commands;

namespace Wallet.Api.Contracts;

// HTTP input shape only. Amount and currency rules live in the Application validators.
// IdempotencyKey is a header, not a body field: a retry sends the same body and header.

public sealed record CreateWalletRequest(Guid OwnerId, WalletOwnerType OwnerType, string Currency)
{
    public CreateWalletCommand ToCommand() => new(OwnerId, OwnerType, Currency);
}

public sealed record MovementRequest(decimal Amount, string Currency, string Reference)
{
    public DepositFundsCommand ToDepositCommand(Guid walletId, string? idempotencyKey) =>
        new(walletId, Amount, Currency, Reference, idempotencyKey);

    public HoldFundsCommand ToHoldCommand(Guid walletId) => new(walletId, Amount, Currency, Reference);

    public ReleaseFundsCommand ToReleaseCommand(Guid walletId) => new(walletId, Amount, Currency, Reference);

    public WithdrawFundsCommand ToWithdrawCommand(Guid walletId, string? idempotencyKey) =>
        new(walletId, Amount, Currency, Reference, idempotencyKey);
}

public sealed record TransferRequest(Guid DestinationWalletId, decimal Amount, string Currency, string Reference)
{
    public TransferFundsCommand ToCommand(Guid walletId, string? idempotencyKey) =>
        new(walletId, DestinationWalletId, Amount, Currency, Reference, idempotencyKey);
}

public sealed record ReversalRequest([property: Required, StringLength(128)] string Reference)
{
    public ReverseDepositCommand ToCommand(Guid walletId, string? idempotencyKey) =>
        new(walletId, Reference, idempotencyKey);
}

public sealed record CreatePaymentRequest(Guid TenantId, decimal Amount, string Currency, string? Reference = null)
{
    public CreatePaymentCommand ToCommand(string? idempotencyKey) =>
        new(TenantId, Amount, Currency, Reference, idempotencyKey);
}
