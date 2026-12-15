using System.Text.Json;
using BuildingBlocks.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Messaging.Outbox;

/// <summary>
/// Adds the outbox row to the service's DbContext. It does not call SaveChanges:
/// the repository that saves the aggregate commits both rows in one transaction.
/// </summary>
public sealed class EfOutbox<TContext>(TContext context, TimeProvider clock) : IIntegrationEventOutbox
    where TContext : DbContext
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task EnqueueAsync<T>(T message, CancellationToken cancellationToken = default) where T : class
    {
        var payload = JsonSerializer.Serialize(message, Json);
        var row = OutboxMessage.Create(message.GetType(), payload, clock.GetUtcNow());
        context.Set<OutboxMessage>().Add(row);

        return Task.CompletedTask;
    }
}
