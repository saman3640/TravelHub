using BuildingBlocks.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using TravelHub.Wallet.Domain.Entities;
using Wallet.Application.Abstractions;

namespace Wallet.Infrastructure.Persistence;

/// <summary>
/// Idempotency backed by a unique index. The record is written before the operation,
/// so a concurrent duplicate loses at the database, not in a lock in application memory.
/// A failed operation removes its own record, so the client can retry.
/// </summary>
public sealed class EfIdempotencyStore(WalletDbContext context, TimeProvider clock) : IIdempotencyStore
{
    public async Task<string> ExecuteAsync(
        string scope,
        string key,
        string requestHash,
        Func<Task<string>> operation,
        CancellationToken cancellationToken)
    {
        var existing = await context.IdempotencyRecords
            .FirstOrDefaultAsync(record => record.Scope == scope && record.Key == key, cancellationToken);

        if (existing is not null)
        {
            return Replay(existing, requestHash);
        }

        var record = IdempotencyRecord.Start(scope, key, requestHash, clock);
        context.IdempotencyRecords.Add(record);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Another request inserted the same key a moment ago. Its answer is the truth.
            context.Entry(record).State = EntityState.Detached;

            var winner = await context.IdempotencyRecords
                .FirstAsync(entry => entry.Scope == scope && entry.Key == key, cancellationToken);

            return Replay(winner, requestHash);
        }

        try
        {
            var response = await operation();

            record.Complete(response, clock);
            await context.SaveChangesAsync(cancellationToken);

            return response;
        }
        catch
        {
            // No half-finished key may block a later retry.
            context.IdempotencyRecords.Remove(record);
            await context.SaveChangesAsync(CancellationToken.None);
            throw;
        }
    }

    private static string Replay(IdempotencyRecord record, string requestHash)
    {
        if (!string.Equals(record.RequestHash, requestHash, StringComparison.Ordinal))
        {
            throw DomainException.Create(
                "idempotency.key_conflict",
                "This Idempotency-Key was used with a different request body.");
        }

        return record.ResponseJson
            ?? throw DomainException.Create(
                "idempotency.in_progress",
                "A request with this Idempotency-Key is still running. Retry in a moment.");
    }
}
