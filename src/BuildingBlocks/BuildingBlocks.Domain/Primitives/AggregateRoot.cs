namespace BuildingBlocks.Domain.Primitives;

/// <summary>
/// Consistency boundary. Only an aggregate root is loaded from a repository and
/// only the root may raise domain events. External objects hold its Id, not a reference.
/// </summary>
public abstract class AggregateRoot<TId> : Entity<TId>
    where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected AggregateRoot(TId id)
        : base(id)
    {
    }

    protected AggregateRoot()
    {
    }

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Optimistic concurrency token, mapped by EF Core as "xmin" for PostgreSQL.
    /// </summary>
    public byte[]? RowVersion { get; protected set; }

    /// <summary>
    /// Aggregate version. Grows with every state change caused by a domain operation.
    /// </summary>
    public int Version { get; protected set; }

    protected void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
        Version++;
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
