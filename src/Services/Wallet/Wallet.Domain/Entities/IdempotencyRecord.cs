using BuildingBlocks.Domain.Primitives;
using TravelHub.Wallet.Domain.Ids;

namespace TravelHub.Wallet.Domain.Entities;

/// <summary>
/// A written answer for a client retry. The unique index on (Scope, Key) makes the
/// database the referee: two identical requests cannot both start the operation.
/// </summary>
public sealed class IdempotencyRecord : Entity<IdempotencyRecordId>
{
    private IdempotencyRecord()
    {
    }

    private IdempotencyRecord(
        IdempotencyRecordId id,
        string scope,
        string key,
        string requestHash,
        DateTimeOffset createdAt)
        : base(id)
    {
        Scope = scope;
        Key = key;
        RequestHash = requestHash;
        CreatedAt = createdAt;
    }

    /// <summary>Where the key applies, for example "wallet:9f1c".</summary>
    public string Scope { get; } = string.Empty;

    public string Key { get; } = string.Empty;

    /// <summary>A hash of the request body. The same key with a different body is a client bug.</summary>
    public string RequestHash { get; } = string.Empty;

    public string? ResponseJson { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset? CompletedAt { get; private set; }

    public bool IsComplete => ResponseJson is not null;

    public static IdempotencyRecord Start(string scope, string key, string requestHash, TimeProvider clock) =>
        new(IdempotencyRecordId.New(), scope, key, requestHash, clock.GetUtcNow());

    public void Complete(string responseJson, TimeProvider clock)
    {
        ResponseJson = responseJson;
        CompletedAt = clock.GetUtcNow();
    }
}
