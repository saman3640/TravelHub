using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Messaging.Inbox;

/// <summary>
/// Inbox on the service's own DbContext. The unique primary key (message_id, consumer)
/// is the referee: two concurrent deliveries of the same message cannot both insert.
/// </summary>
public sealed class EfInboxStore<TContext>(TContext context, TimeProvider clock) : IInboxStore
    where TContext : DbContext
{
    public async Task<bool> TryBeginAsync(string consumer, Guid messageId, CancellationToken cancellationToken)
    {
        var set = context.Set<InboxMessage>();

        if (await set.AnyAsync(message => message.MessageId == messageId && message.Consumer == consumer, cancellationToken))
        {
            return false;
        }

        var entry = new InboxMessage(messageId, consumer, clock.GetUtcNow());
        set.Add(entry);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            // Another delivery inserted the same key between the check and the insert.
            context.Entry(entry).State = EntityState.Detached;

            if (await set.AnyAsync(message => message.MessageId == messageId && message.Consumer == consumer, cancellationToken))
            {
                return false;
            }

            throw;
        }
    }

    public async Task ReleaseAsync(string consumer, Guid messageId, CancellationToken cancellationToken)
    {
        var existing = await context.Set<InboxMessage>()
            .FindAsync([messageId, consumer], cancellationToken);

        if (existing is null)
        {
            return;
        }

        context.Set<InboxMessage>().Remove(existing);
        await context.SaveChangesAsync(cancellationToken);
    }
}
