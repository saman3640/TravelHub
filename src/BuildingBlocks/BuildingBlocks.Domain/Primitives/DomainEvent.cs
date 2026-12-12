namespace BuildingBlocks.Domain.Primitives;

/// <summary>
/// Base record for domain events. It gives every event a unique id and the time it
/// happened, so handlers and logs can de-duplicate.
/// </summary>
public abstract record DomainEvent(DateTimeOffset OccurredOn) : IDomainEvent
{
    public Guid EventId { get; } = Guid.NewGuid();
}
