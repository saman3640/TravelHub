using BuildingBlocks.Application.Messaging;
using TravelHub.Wallet.Domain.Enums;
using Wallet.Application.Views;

namespace Wallet.Application.Commands;

public sealed record CreateWalletCommand(Guid OwnerId, WalletOwnerType OwnerType, string Currency)
    : ICommand<WalletView>;

public sealed record DepositFundsCommand(Guid WalletId, decimal Amount, string Currency, string Reference)
    : ICommand<WalletView>;

public sealed record HoldFundsCommand(Guid WalletId, decimal Amount, string Currency, string Reference)
    : ICommand<WalletView>;

public sealed record ReleaseFundsCommand(Guid WalletId, decimal Amount, string Currency, string Reference)
    : ICommand<WalletView>;

public sealed record TransferFundsCommand(
    Guid WalletId,
    Guid DestinationWalletId,
    decimal Amount,
    string Currency,
    string Reference) : ICommand<WalletView>;
