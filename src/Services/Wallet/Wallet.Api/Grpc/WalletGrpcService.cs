using System.Globalization;
using BuildingBlocks.Domain.ValueObjects;
using Grpc.Core;
using TravelHub.Grpc.Wallet;
using TravelHub.Wallet.Domain.Ids;
using Wallet.Application.Abstractions;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;

namespace Wallet.Api.Grpc;

/// <summary>
/// Balance reads over gRPC. Money crosses the wire as a string: protobuf has no decimal
/// and a double would lose cents.
/// </summary>
public sealed class WalletGrpcService(IWalletRepository repository) : WalletLedger.WalletLedgerBase
{
    public override async Task<BalanceReply> GetBalance(
        GetBalanceRequest request,
        ServerCallContext context)
    {
        var wallet = await LoadAsync(request.WalletId, context.CancellationToken);

        return Map(wallet, sequence: 1);
    }

    /// <summary>
    /// Server streaming: the call stays open. The server checks the balance and sends a
    /// line only when the number changed, so a quiet wallet produces no traffic.
    /// </summary>
    public override async Task WatchBalance(
        WatchBalanceRequest request,
        IServerStreamWriter<BalanceReply> responseStream,
        ServerCallContext context)
    {
        var walletId = ParseWalletId(request.WalletId);
        var maxUpdates = request.MaxUpdates <= 0 ? 100 : request.MaxUpdates;

        string? lastFingerprint = null;
        long sequence = 0;

        while (!context.CancellationToken.IsCancellationRequested && sequence < maxUpdates)
        {
            var wallet = await repository.GetByIdAsync(walletId, context.CancellationToken);
            var fingerprint = $"{wallet.Available.Amount}|{wallet.Held.Amount}";

            if (fingerprint != lastFingerprint)
            {
                lastFingerprint = fingerprint;
                sequence++;

                await responseStream.WriteAsync(Map(wallet, sequence));
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), context.CancellationToken);
        }
    }

    /// <summary>
    /// Bidirectional streaming as a dry run: the client sends many checks on one
    /// connection and gets one answer each, in order. No money moves; a real transfer
    /// needs the idempotent unary endpoint.
    /// </summary>
    public override async Task CheckTransfers(
        IAsyncStreamReader<CheckTransferRequest> requestStream,
        IServerStreamWriter<CheckTransferReply> responseStream,
        ServerCallContext context)
    {
        await foreach (var request in requestStream.ReadAllAsync(context.CancellationToken))
        {
            await responseStream.WriteAsync(await CheckAsync(request, context.CancellationToken));
        }
    }

    private async Task<CheckTransferReply> CheckAsync(
        CheckTransferRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var source = await repository.GetByIdAsync(ParseWalletId(request.SourceWalletId), cancellationToken);
            var destination = await repository.GetByIdAsync(ParseWalletId(request.DestinationWalletId), cancellationToken);

            if (!decimal.TryParse(request.Amount, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount)
                || amount <= 0)
            {
                return Rejected("amount must be a positive decimal string.");
            }

            if (!string.Equals(request.Currency, source.Currency.Code, StringComparison.Ordinal))
            {
                return Rejected($"The source wallet holds {source.Currency.Code}.");
            }

            if (!source.Currency.Equals(destination.Currency))
            {
                return Rejected("The two wallets use different currencies.");
            }

            return amount > source.Available.Amount
                ? Rejected("insufficient_funds")
                : new CheckTransferReply { Accepted = true };
        }
        catch (BuildingBlocks.Domain.Exceptions.DomainException exception)
        {
            return Rejected(exception.Code ?? "wallet.unknown");
        }
    }

    private async Task<WalletAggregate> LoadAsync(string walletId, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(ParseWalletId(walletId), cancellationToken);

    private static WalletId ParseWalletId(string value) =>
        Guid.TryParse(value, out var id)
            ? new WalletId(id)
            : throw new RpcException(new Status(StatusCode.InvalidArgument, "wallet_id must be a GUID."));

    private static CheckTransferReply Rejected(string reason) => new() { Accepted = false, Reason = reason };

    private static BalanceReply Map(WalletAggregate wallet, long sequence) => new()
    {
        WalletId = wallet.Id.Value.ToString(),
        Available = Format(wallet.Available),
        Held = Format(wallet.Held),
        Currency = wallet.Currency.Code,
        Sequence = sequence,
    };

    private static string Format(Money money) =>
        money.Amount.ToString("0.00", CultureInfo.InvariantCulture);
}
