using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BuildingBlocks.Domain.Exceptions;
using Wallet.Application.Abstractions;
using Wallet.Application.Views;

namespace Wallet.Application.Handlers;

/// <summary>
/// Two rules for every money request:
///   1. It needs an Idempotency-Key, so a retry cannot move money twice.
///   2. The same key with a different body is a client bug, not a retry.
/// </summary>
internal static class IdempotentOperation
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task<WalletView> WalletAsync(
        IIdempotencyStore store,
        string scope,
        string? key,
        string requestHash,
        Func<Task<WalletView>> operation,
        CancellationToken cancellationToken)
    {
        var json = await ExecuteAsync(store, scope, key, requestHash, async () =>
            JsonSerializer.Serialize(await operation(), Json), cancellationToken);

        return JsonSerializer.Deserialize<WalletView>(json, Json)
            ?? throw new InvalidOperationException("The stored wallet answer is not readable.");
    }

    public static async Task<PaymentView> PaymentAsync(
        IIdempotencyStore store,
        string scope,
        string? key,
        string requestHash,
        Func<Task<PaymentView>> operation,
        CancellationToken cancellationToken)
    {
        var json = await ExecuteAsync(store, scope, key, requestHash, async () =>
            JsonSerializer.Serialize(await operation(), Json), cancellationToken);

        return JsonSerializer.Deserialize<PaymentView>(json, Json)
            ?? throw new InvalidOperationException("The stored payment answer is not readable.");
    }

    /// <summary>A stable hash of the business fields, never of the key itself.</summary>
    public static string Fingerprint(params object?[] values) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            string.Join('|', values.Select(value => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture))))));

    private static Task<string> ExecuteAsync(
        IIdempotencyStore store,
        string scope,
        string? key,
        string requestHash,
        Func<Task<string>> operation,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw DomainException.Create(
                "idempotency.key_required",
                "Send an Idempotency-Key header. A money request must be safe to retry.");
        }

        return store.ExecuteAsync(scope, key.Trim(), requestHash, operation, cancellationToken);
    }
}
