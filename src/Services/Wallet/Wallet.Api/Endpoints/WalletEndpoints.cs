using BuildingBlocks.Domain.ValueObjects;
using BuildingBlocks.Web.Paging;
using BuildingBlocks.Web.Validation;
using Microsoft.AspNetCore.Http.HttpResults;
using TravelHub.Wallet.Domain.Ids;
using Wallet.Api.Contracts;
using Wallet.Infrastructure.Persistence;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;

namespace Wallet.Api.Endpoints;

public static class WalletEndpoints
{
    public static IEndpointRouteBuilder MapWalletEndpoints(this IEndpointRouteBuilder app)
    {
        var wallets = app.MapGroup("/api/wallets").WithTags("Wallets");

        wallets.MapPost("/", Create)
            .AddEndpointFilter<ValidationFilter<CreateWalletRequest>>()
            .WithName("CreateWallet");

        wallets.MapGet("/", List)
            .WithName("ListWallets");

        wallets.MapGet("/{walletId:guid}", Get)
            .WithName("GetWallet");

        wallets.MapGet("/{walletId:guid}/entries", ListEntries)
            .WithName("ListWalletEntries")
            .WithSummary("Returns the append-only ledger of the wallet.");

        wallets.MapPost("/{walletId:guid}/deposits", Deposit)
            .AddEndpointFilter<ValidationFilter<MovementRequest>>()
            .WithName("DepositFunds");

        wallets.MapPost("/{walletId:guid}/holds", Hold)
            .AddEndpointFilter<ValidationFilter<MovementRequest>>()
            .WithName("HoldFunds");

        wallets.MapPost("/{walletId:guid}/holds/release", ReleaseHold)
            .AddEndpointFilter<ValidationFilter<MovementRequest>>()
            .WithName("ReleaseHeldFunds");

        wallets.MapPost("/{walletId:guid}/transfers", Transfer)
            .AddEndpointFilter<ValidationFilter<TransferRequest>>()
            .WithName("TransferFunds");

        return app;
    }

    private static async Task<Created<WalletResponse>> Create(
        CreateWalletRequest request,
        IWalletRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var wallet = WalletAggregate.Create(
            request.OwnerId,
            request.OwnerType,
            Currency.From(request.Currency),
            clock);

        await repository.AddAsync(wallet, cancellationToken);

        return TypedResults.Created($"/api/wallets/{wallet.Id.Value}", WalletResponse.From(wallet));
    }

    private static async Task<Ok<PagedResult<WalletResponse>>> List(
        IWalletRepository repository,
        Guid? ownerId = null,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var wallets = await repository.ListAllAsync(ownerId, cancellationToken);
        var items = wallets.Select(WalletResponse.From);

        return TypedResults.Ok(Paging.From(items, page, pageSize));
    }

    private static async Task<Ok<WalletResponse>> Get(
        Guid walletId,
        IWalletRepository repository,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(WalletResponse.From(
            await repository.GetByIdAsync(new WalletId(walletId), cancellationToken)));

    private static async Task<Ok<PagedResult<LedgerEntryResponse>>> ListEntries(
        Guid walletId,
        IWalletRepository repository,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var wallet = await repository.GetByIdAsync(new WalletId(walletId), cancellationToken);

        var entries = wallet.Entries
            .OrderByDescending(entry => entry.CreatedAt)
            .Select(LedgerEntryResponse.From);

        return TypedResults.Ok(Paging.From(entries, page, pageSize));
    }

    private static async Task<Ok<WalletResponse>> Deposit(
        Guid walletId,
        MovementRequest request,
        IWalletRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var wallet = await repository.GetByIdAsync(new WalletId(walletId), cancellationToken);
        wallet.Deposit(Money.Of(request.Amount, Currency.From(request.Currency)), request.Reference, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(WalletResponse.From(wallet));
    }

    private static async Task<Ok<WalletResponse>> Hold(
        Guid walletId,
        MovementRequest request,
        IWalletRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var wallet = await repository.GetByIdAsync(new WalletId(walletId), cancellationToken);
        wallet.Hold(Money.Of(request.Amount, Currency.From(request.Currency)), request.Reference, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(WalletResponse.From(wallet));
    }

    private static async Task<Ok<WalletResponse>> ReleaseHold(
        Guid walletId,
        MovementRequest request,
        IWalletRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var wallet = await repository.GetByIdAsync(new WalletId(walletId), cancellationToken);
        wallet.ReleaseHold(Money.Of(request.Amount, Currency.From(request.Currency)), request.Reference, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(WalletResponse.From(wallet));
    }

    private static async Task<Ok<WalletResponse>> Transfer(
        Guid walletId,
        TransferRequest request,
        IWalletRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var wallet = await repository.GetByIdAsync(new WalletId(walletId), cancellationToken);
        wallet.TransferTo(
            new WalletId(request.DestinationWalletId),
            Money.Of(request.Amount, Currency.From(request.Currency)),
            request.Reference,
            clock);

        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(WalletResponse.From(wallet));
    }
}
