using System.Security.Claims;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using TravelHub.Wallet.Domain.Enums;
using Wallet.Api.Contracts;
using Wallet.Application.Queries;
using Wallet.Application.Views;

namespace Wallet.Api.Endpoints;

/// <summary>
/// Money endpoints need both a permission and an Idempotency-Key. A read needs only the
/// permission. The key is a header so a client retry sends exactly the same request.
/// A tenant user can touch only a wallet owned by its own tenant. Any other wallet is
/// reported as not found, so its existence is not revealed.
/// </summary>
public static class WalletEndpoints
{
    private const string IdempotencyHeader = "Idempotency-Key";

    public static IEndpointRouteBuilder MapWalletEndpoints(this IEndpointRouteBuilder app)
    {
        var wallets = app.MapGroup("/api/wallets")
            .WithTags("Wallets")
            .RequireAuthorization(Permissions.WalletRead);

        wallets.MapPost("/", Create)
            .RequireAuthorization(Permissions.WalletOperate)
            .WithName("CreateWallet");
        wallets.MapGet("/", List).WithName("ListWallets");
        wallets.MapGet("/{walletId:guid}", Get).WithName("GetWallet");
        wallets.MapGet("/{walletId:guid}/entries", ListEntries).WithName("ListWalletEntries");

        wallets.MapPost("/{walletId:guid}/deposits", Deposit)
            .RequireAuthorization(Permissions.WalletOperate)
            .WithName("DepositFunds");
        wallets.MapPost("/{walletId:guid}/withdrawals", Withdraw)
            .RequireAuthorization(Permissions.WalletOperate)
            .WithName("WithdrawFunds");
        wallets.MapPost("/{walletId:guid}/reversals", ReverseDeposit)
            .RequireAuthorization(Permissions.WalletOperate)
            .WithName("ReverseDeposit");
        wallets.MapPost("/{walletId:guid}/holds", Hold)
            .RequireAuthorization(Permissions.WalletOperate)
            .WithName("HoldFunds");
        wallets.MapPost("/{walletId:guid}/holds/release", ReleaseHold)
            .RequireAuthorization(Permissions.WalletOperate)
            .WithName("ReleaseHeldFunds");
        wallets.MapPost("/{walletId:guid}/transfers", Transfer)
            .RequireAuthorization(Permissions.WalletOperate)
            .WithName("TransferFunds");

        return app;
    }

    private static async Task<Created<WalletView>> Create(
        CreateWalletRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        // A tenant user may create only a Tenant wallet for its own tenant.
        var ownerId = user.Resolve(request.OwnerId) ?? request.OwnerId;

        if (!user.IsPlatformOperator() && request.OwnerType != WalletOwnerType.Tenant)
        {
            throw DomainException.Create("tenant.forbidden", "This token may create only a tenant wallet.");
        }

        var view = await sender.SendAsync(request.ToCommand() with { OwnerId = ownerId }, cancellationToken);

        return TypedResults.Created($"/api/wallets/{view.Id}", view);
    }

    private static async Task<Ok<PagedResult<WalletView>>> List(
        ClaimsPrincipal user,
        ISender sender,
        Guid? ownerId = null,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        TypedResults.Ok(await sender.SendAsync(
            new ListWalletsQuery(user.Resolve(ownerId), page, pageSize),
            cancellationToken));

    private static async Task<Ok<WalletView>> Get(
        Guid walletId,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await RequireWalletAccessAsync(user, walletId, sender, cancellationToken));

    private static async Task<Ok<PagedResult<LedgerEntryView>>> ListEntries(
        Guid walletId,
        ClaimsPrincipal user,
        ISender sender,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        await RequireWalletAccessAsync(user, walletId, sender, cancellationToken);

        return TypedResults.Ok(await sender.SendAsync(
            new ListLedgerEntriesQuery(walletId, page, pageSize),
            cancellationToken));
    }

    private static async Task<Ok<WalletView>> Deposit(
        Guid walletId,
        MovementRequest request,
        [FromHeader(Name = IdempotencyHeader)] string? idempotencyKey,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await RequireWalletAccessAsync(user, walletId, sender, cancellationToken);

        return TypedResults.Ok(await sender.SendAsync(
            request.ToDepositCommand(walletId, idempotencyKey),
            cancellationToken));
    }

    private static async Task<Ok<WalletView>> Withdraw(
        Guid walletId,
        MovementRequest request,
        [FromHeader(Name = IdempotencyHeader)] string? idempotencyKey,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await RequireWalletAccessAsync(user, walletId, sender, cancellationToken);

        return TypedResults.Ok(await sender.SendAsync(
            request.ToWithdrawCommand(walletId, idempotencyKey),
            cancellationToken));
    }

    private static async Task<Ok<WalletView>> ReverseDeposit(
        Guid walletId,
        ReversalRequest request,
        [FromHeader(Name = IdempotencyHeader)] string? idempotencyKey,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await RequireWalletAccessAsync(user, walletId, sender, cancellationToken);

        return TypedResults.Ok(await sender.SendAsync(
            request.ToCommand(walletId, idempotencyKey),
            cancellationToken));
    }

    private static async Task<Ok<WalletView>> Hold(
        Guid walletId,
        MovementRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await RequireWalletAccessAsync(user, walletId, sender, cancellationToken);

        return TypedResults.Ok(await sender.SendAsync(request.ToHoldCommand(walletId), cancellationToken));
    }

    private static async Task<Ok<WalletView>> ReleaseHold(
        Guid walletId,
        MovementRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        await RequireWalletAccessAsync(user, walletId, sender, cancellationToken);

        return TypedResults.Ok(await sender.SendAsync(request.ToReleaseCommand(walletId), cancellationToken));
    }

    private static async Task<Ok<WalletView>> Transfer(
        Guid walletId,
        TransferRequest request,
        [FromHeader(Name = IdempotencyHeader)] string? idempotencyKey,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        // Both sides must belong to the caller's scope. A tenant cannot move money
        // into or out of another tenant's wallet.
        await RequireWalletAccessAsync(user, walletId, sender, cancellationToken);
        await RequireWalletAccessAsync(user, request.DestinationWalletId, sender, cancellationToken);

        return TypedResults.Ok(await sender.SendAsync(
            request.ToCommand(walletId, idempotencyKey),
            cancellationToken));
    }

    private static async Task<WalletView> RequireWalletAccessAsync(
        ClaimsPrincipal user,
        Guid walletId,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var scope = user.Resolve(null);
        var view = await sender.SendAsync(new GetWalletQuery(walletId), cancellationToken);

        if (scope is not null && (view.OwnerType != nameof(WalletOwnerType.Tenant) || view.OwnerId != scope.Value))
        {
            throw DomainException.Create("wallet.not_found", $"Wallet '{walletId}' does not exist.");
        }

        return view;
    }
}
