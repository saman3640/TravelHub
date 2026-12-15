namespace BuildingBlocks.Messaging.Inbox;

/// <summary>
/// One consumed message. The key is (MessageId, Consumer): a redelivered message with the
/// same id is visible in the table and the consumer skips it.
/// </summary>
public sealed class InboxMessage
{
    private InboxMessage()
    {
    }

    public InboxMessage(Guid messageId, string consumer, DateTimeOffset processedOn)
    {
        MessageId = messageId;
        Consumer = consumer;
        ProcessedOn = processedOn;
    }

    public Guid MessageId { get; private set; }

    public string Consumer { get; private set; } = string.Empty;

    public DateTimeOffset ProcessedOn { get; private set; }
}
