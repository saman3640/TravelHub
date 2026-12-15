namespace BuildingBlocks.Messaging.Outbox;

/// <summary>
/// One integration event waiting to be published. The row is written in the same
/// transaction as the business change, so an event can never be lost and a rolled-back
/// change can never publish an event.
/// </summary>
public sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    private OutboxMessage(Guid id, DateTimeOffset occurredOn, string type, string payload)
    {
        Id = id;
        OccurredOn = occurredOn;
        Type = type;
        Payload = payload;
        NextAttemptOn = occurredOn;
    }

    public Guid Id { get; private set; }

    public DateTimeOffset OccurredOn { get; private set; }

    /// <summary>Assembly-qualified name of the event type; the dispatcher rebuilds the object from it.</summary>
    public string Type { get; private set; } = string.Empty;

    public string Payload { get; private set; } = string.Empty;

    public DateTimeOffset? ProcessedOn { get; private set; }

    public int Attempts { get; private set; }

    public DateTimeOffset NextAttemptOn { get; private set; }

    public string? Error { get; private set; }

    public static OutboxMessage Create(Type messageType, string payload, DateTimeOffset now) =>
        new(Guid.NewGuid(), now, messageType.AssemblyQualifiedName ?? messageType.FullName!, payload);

    public void MarkProcessed(DateTimeOffset now)
    {
        ProcessedOn = now;
        Error = null;
    }

    public void MarkFailed(string error, DateTimeOffset now, TimeSpan delay)
    {
        Attempts++;
        Error = error.Length > 1024 ? error[..1024] : error;
        NextAttemptOn = now + delay;
    }
}
