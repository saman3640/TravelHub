using MassTransit;

namespace BuildingBlocks.Messaging.Inbox;

/// <summary>
/// Consumer filter for idempotent handling. It claims the MessageId in the inbox table
/// before the consumer runs. A duplicate delivery stops here; a failed handle releases
/// the claim so the broker retry can run the consumer again.
/// </summary>
public sealed class InboxFilter<T>(IInboxStore inbox) : IFilter<ConsumeContext<T>>
    where T : class
{
    public async Task Send(ConsumeContext<T> context, IPipe<ConsumeContext<T>> next)
    {
        var consumer = typeof(T).FullName ?? typeof(T).Name;
        var messageId = context.MessageId
            ?? throw new InvalidOperationException("A consumed message must have a MessageId.");

        if (!await inbox.TryBeginAsync(consumer, messageId, context.CancellationToken))
        {
            // The message was handled before. Acknowledge it and stop.
            return;
        }

        try
        {
            await next.Send(context);
        }
        catch
        {
            await inbox.ReleaseAsync(consumer, messageId, CancellationToken.None);
            throw;
        }
    }

    public void Probe(ProbeContext context) => context.CreateFilterScope("inbox");
}
