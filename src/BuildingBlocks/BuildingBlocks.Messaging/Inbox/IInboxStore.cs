namespace BuildingBlocks.Messaging.Inbox;

public interface IInboxStore
{
    /// <summary>
    /// Claims a message for a consumer. Returns false when the same MessageId was already
    /// handled by this consumer (the unique key rejects the duplicate insert).
    /// </summary>
    Task<bool> TryBeginAsync(string consumer, Guid messageId, CancellationToken cancellationToken);

    /// <summary>Removes the claim after a failed handle so a retry can run the consumer again.</summary>
    Task ReleaseAsync(string consumer, Guid messageId, CancellationToken cancellationToken);
}
