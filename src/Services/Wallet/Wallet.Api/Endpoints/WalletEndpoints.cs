using BuildingBlocks.Domain.ValueObjects;
using BuildingBlocks.Web.Paging;
using BuildingBlocks.Web.Validation;
using Microsoft.AspNetCore.Http.HttpResults;
using TravelHub.Wallet.Domain.Ids;
using Wallet.Api.Contracts;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;
using Wallet.Api.Persistence;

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

    private static Created<WalletResponse> Create(CreateWalletRequest request, IWalletRepository repository, TimeProvider clock)
    {
        var wallet = WalletAggregate.Create(
            request.OwnerId,
            request.OwnerType,
            Currency.From(request.Currency),
            clock);

        repository.Add(wallet);

        return TypedResults.Created($"/api/wallets/{wallet.Id.Value}", WalletResponse.From(wallet));
    }

    private static Ok<PagedResult<WalletResponse>> List(
        IWalletRepository repository,
        Guid? ownerId = null,
        int page = 1,
        int pageSize = Paging.DefaultPageSize)
    {
        var items = repository.ListAll(ownerId).Select(WalletResponse.From);

        return TypedResults.Ok(Paging.From(items, page, pageSize));
    }

    private static Ok<WalletResponse> Get(Guid walletId, IWalletRepository repository) =>
        TypedResults.Ok(WalletResponse.From(repository.GetById(new WalletId(walletId))));

    private static Ok<PagedResult<LedgerEntryResponse>> ListEntries(
        Guid walletId,
        IWalletRepository repository,
        int page = 1,
        int pageSize = Paging.DefaultPageSize)
    {
        var wallet = repository.GetById(new WalletId(walletId));

        var entries = wallet.Entries
            .OrderByDescending(entry => entry.CreatedAt)
            .Select(entry => new LedgerEntryResponse(
                entry.Id.Value,
                entry.Account.ToString(),
                entry.Type.ToString(),
                entry.Amount.Amount,
                entry.Amount.Currency.Code,
                entry.Reference,
                entry.CreatedAt));

        return TypedResults.Ok(Paging.From(entries, page, pageSize));
    }

    private static Ok<WalletResponse> Deposit(
        Guid walletId,
        MovementRequest request,
        IWalletRepository repository,
        TimeProvider clock)
    {
        var wallet = repository.GetById(new WalletId(walletId));
        wallet.Deposit(Money.Of(request.Amount, Currency.From(request.Currency)), request.Reference, clock);

        return TypedResults.Ok(WalletResponse.From(wallet));
    }

    private static Ok<WalletResponse> Hold(
        Guid walletId,
        MovementRequest request,
        IWalletRepository repository,
        TimeProvider clock)
    {
        var wallet = repository.GetById(new WalletId(walletId));
        wallet.Hold(Money.Of(request.Amount, Currency.From(request.Currency)), request.Reference, clock);

        return TypedResults.Ok(WalletResponse.From(wallet));
    }

    private static Ok<WalletResponse> ReleaseHold(
        Guid walletId,
        MovementRequest request,
        IWalletRepository repository,
        TimeProvider clock)
    {
        var wallet = repository.GetById(new WalletId(walletId));
        wallet.ReleaseHold(Money.Of(request.Amount, Currency.From(request.Currency)), request.Reference, clock);

        return TypedResults.Ok(WalletResponse.From(wallet));
    }

    private static Ok<WalletResponse> Transfer(
        Guid walletId,
        TransferRequest request,
        IWalletRepository repository,
        TimeProvider clock)
    {
        var wallet = repository.GetById(new WalletId(walletId));
        wallet.TransferTo(
            new WalletId(request.DestinationWalletId),
            Money.Of(request.Amount, Currency.From(request.Currency)),
            request.Reference,
            clock);

        return TypedResults.Ok(WalletResponse.From(wallet));
    }
}
