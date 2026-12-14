using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using BuildingBlocks.Domain.ValueObjects;
using TravelHub.Wallet.Domain.Ids;
using Wallet.Application.Abstractions;
using Wallet.Application.Commands;
using Wallet.Application.Queries;
using Wallet.Application.Views;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;

namespace Wallet.Application.Handlers;

public sealed class CreateWalletHandler(IWalletRepository repository, TimeProvider clock)
    : IRequestHandler<CreateWalletCommand, WalletView>
{
    public async Task<WalletView> HandleAsync(CreateWalletCommand request, CancellationToken cancellationToken)
    {
        var wallet = WalletAggregate.Create(
            request.OwnerId,
            request.OwnerType,
            Currency.From(request.Currency),
            clock);

        await repository.AddAsync(wallet, cancellationToken);

        return WalletView.From(wallet);
    }
}

public sealed class DepositFundsHandler(
    IWalletRepository repository,
    IIdempotencyStore idempotency,
    TimeProvider clock) : IRequestHandler<DepositFundsCommand, WalletView>
{
    public Task<WalletView> HandleAsync(DepositFundsCommand request, CancellationToken cancellationToken) =>
        IdempotentOperation.WalletAsync(
            idempotency,
            $"wallet:{request.WalletId}",
            request.IdempotencyKey,
            IdempotentOperation.Fingerprint("deposit", request.WalletId, request.Amount, request.Currency, request.Reference),
            async () =>
            {
                var wallet = await repository.GetByIdAsync(new WalletId(request.WalletId), cancellationToken);

                wallet.Deposit(Money.Of(request.Amount, Currency.From(request.Currency)), request.Reference, clock);
                await repository.SaveChangesAsync(cancellationToken);

                return WalletView.From(wallet);
            },
            cancellationToken);
}

public sealed class HoldFundsHandler(IWalletRepository repository, TimeProvider clock)
    : IRequestHandler<HoldFundsCommand, WalletView>
{
    public async Task<WalletView> HandleAsync(HoldFundsCommand request, CancellationToken cancellationToken)
    {
        var wallet = await repository.GetByIdAsync(new WalletId(request.WalletId), cancellationToken);

        wallet.Hold(Money.Of(request.Amount, Currency.From(request.Currency)), request.Reference, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return WalletView.From(wallet);
    }
}

public sealed class ReleaseFundsHandler(IWalletRepository repository, TimeProvider clock)
    : IRequestHandler<ReleaseFundsCommand, WalletView>
{
    public async Task<WalletView> HandleAsync(ReleaseFundsCommand request, CancellationToken cancellationToken)
    {
        var wallet = await repository.GetByIdAsync(new WalletId(request.WalletId), cancellationToken);

        wallet.ReleaseHold(Money.Of(request.Amount, Currency.From(request.Currency)), request.Reference, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return WalletView.From(wallet);
    }
}

public sealed class WithdrawFundsHandler(
    IWalletRepository repository,
    IIdempotencyStore idempotency,
    TimeProvider clock) : IRequestHandler<WithdrawFundsCommand, WalletView>
{
    public Task<WalletView> HandleAsync(WithdrawFundsCommand request, CancellationToken cancellationToken) =>
        IdempotentOperation.WalletAsync(
            idempotency,
            $"wallet:{request.WalletId}",
            request.IdempotencyKey,
            IdempotentOperation.Fingerprint("withdraw", request.WalletId, request.Amount, request.Currency, request.Reference),
            async () =>
            {
                var wallet = await repository.GetByIdAsync(new WalletId(request.WalletId), cancellationToken);

                wallet.Withdraw(Money.Of(request.Amount, Currency.From(request.Currency)), request.Reference, clock);
                await repository.SaveChangesAsync(cancellationToken);

                return WalletView.From(wallet);
            },
            cancellationToken);
}

public sealed class TransferFundsHandler(
    IWalletRepository repository,
    IIdempotencyStore idempotency,
    TimeProvider clock) : IRequestHandler<TransferFundsCommand, WalletView>
{
    public Task<WalletView> HandleAsync(TransferFundsCommand request, CancellationToken cancellationToken) =>
        IdempotentOperation.WalletAsync(
            idempotency,
            $"wallet:{request.WalletId}",
            request.IdempotencyKey,
            IdempotentOperation.Fingerprint(
                "transfer",
                request.WalletId,
                request.DestinationWalletId,
                request.Amount,
                request.Currency,
                request.Reference),
            async () =>
            {
                var source = await repository.GetByIdAsync(new WalletId(request.WalletId), cancellationToken);
                var destination = await repository.GetByIdAsync(
                    new WalletId(request.DestinationWalletId),
                    cancellationToken);

                var amount = Money.Of(request.Amount, Currency.From(request.Currency));

                // Both sides are in one DbContext, so one SaveChanges commits both.
                source.TransferTo(destination.Id, amount, request.Reference, clock);
                destination.ReceiveTransfer(amount, request.Reference, clock);

                await repository.SaveChangesAsync(cancellationToken);

                return WalletView.From(source);
            },
            cancellationToken);
}

public sealed class ReverseDepositHandler(
    IWalletRepository repository,
    IIdempotencyStore idempotency,
    TimeProvider clock) : IRequestHandler<ReverseDepositCommand, WalletView>
{
    public Task<WalletView> HandleAsync(ReverseDepositCommand request, CancellationToken cancellationToken) =>
        IdempotentOperation.WalletAsync(
            idempotency,
            $"wallet:{request.WalletId}",
            request.IdempotencyKey,
            IdempotentOperation.Fingerprint("reverse", request.WalletId, request.Reference),
            async () =>
            {
                var wallet = await repository.GetByIdAsync(new WalletId(request.WalletId), cancellationToken);

                wallet.ReverseDeposit(request.Reference, clock);
                await repository.SaveChangesAsync(cancellationToken);

                return WalletView.From(wallet);
            },
            cancellationToken);
}

public sealed class GetWalletHandler(IWalletRepository repository) : IRequestHandler<GetWalletQuery, WalletView>
{
    public async Task<WalletView> HandleAsync(GetWalletQuery request, CancellationToken cancellationToken) =>
        WalletView.From(await repository.GetByIdAsync(new WalletId(request.WalletId), cancellationToken));
}

public sealed class ListWalletsHandler(IWalletRepository repository)
    : IRequestHandler<ListWalletsQuery, PagedResult<WalletView>>
{
    public async Task<PagedResult<WalletView>> HandleAsync(ListWalletsQuery request, CancellationToken cancellationToken)
    {
        var wallets = await repository.ListAllAsync(request.OwnerId, cancellationToken);

        return Paging.From(wallets.Select(WalletView.From), request.Page, request.PageSize);
    }
}

public sealed class ListLedgerEntriesHandler(IWalletRepository repository)
    : IRequestHandler<ListLedgerEntriesQuery, PagedResult<LedgerEntryView>>
{
    public async Task<PagedResult<LedgerEntryView>> HandleAsync(
        ListLedgerEntriesQuery request,
        CancellationToken cancellationToken)
    {
        var wallet = await repository.GetByIdAsync(new WalletId(request.WalletId), cancellationToken);

        var entries = wallet.Entries
            .OrderByDescending(entry => entry.CreatedAt)
            .Select(LedgerEntryView.From);

        return Paging.From(entries, request.Page, request.PageSize);
    }
}
