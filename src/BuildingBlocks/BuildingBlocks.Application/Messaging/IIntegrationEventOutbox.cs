namespace BuildingBlocks.Application.Messaging;

/// <summary>
/// Writes an integration event to the outbox table inside the caller's unit of work.
/// The caller's SaveChanges commits the business change and the event together.
/// The implementation lives in BuildingBlocks.Messaging so Application stays free of EF.
/// </summary>
public interface IIntegrationEventOutbox
{
    Task EnqueueAsync<T>(T message, CancellationToken cancellationToken = default) where T : class;
}
