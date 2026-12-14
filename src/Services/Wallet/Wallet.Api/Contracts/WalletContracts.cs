using System.ComponentModel.DataAnnotations;
using TravelHub.Wallet.Domain.Enums;
using Wallet.Application.Commands;

namespace Wallet.Api.Contracts;

// HTTP input shape only. Amount and currency rules live in the Application validators.

public sealed record CreateWalletRequest(Guid OwnerId, WalletOwnerType OwnerType, string Currency)
{
    public CreateWalletCommand ToCommand() => new(OwnerId, OwnerType, Currency);
}

public sealed record MovementRequest(decimal Amount, string Currency, string Reference)
{
    public DepositFundsCommand ToDepositCommand(Guid walletId) => new(walletId, Amount, Currency, Reference);

    public HoldFundsCommand ToHoldCommand(Guid walletId) => new(walletId, Amount, Currency, Reference);

    public ReleaseFundsCommand ToReleaseCommand(Guid walletId) => new(walletId, Amount, Currency, Reference);
}

public sealed record TransferRequest(Guid DestinationWalletId, decimal Amount, string Currency, string Reference)
{
    public TransferFundsCommand ToCommand(Guid walletId) =>
        new(walletId, DestinationWalletId, Amount, Currency, Reference);
}
