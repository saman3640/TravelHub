namespace BuildingBlocks.Domain.Primitives;

/// <summary>
/// A fact that already happened inside one bounded context.
/// Domain events stay inside the service; integration events are the public
/// contract used to cross a service boundary (see BuildingBlocks.Contracts).
/// </summary>
public interface IDomainEvent
{
    Guid EventId { get; }

    DateTimeOffset OccurredOn { get; }
}
