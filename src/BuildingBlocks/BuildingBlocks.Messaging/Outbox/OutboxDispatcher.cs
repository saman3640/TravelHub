using System.Text.Json;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Messaging.Outbox;

/// <summary>
/// Polls the outbox table and publishes each pending row to the broker. A row is marked
/// processed only after the broker accepted it. A failed publish stays pending and is
/// retried with exponential backoff, so a broker outage does not lose the event.
/// </summary>
public sealed partial class OutboxDispatcher<TContext>(
    IServiceScopeFactory scopeFactory,
    TimeProvider clock,
    ILogger<OutboxDispatcher<TContext>> logger) : BackgroundService
    where TContext : DbContext
{
    private const int BatchSize = 20;
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await DispatchPendingAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                LogLoopFailed(logger, exception);
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task DispatchPendingAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        var now = clock.GetUtcNow();
        var pending = await context.Set<OutboxMessage>()
            .Where(message => message.ProcessedOn == null && message.NextAttemptOn <= now)
            .OrderBy(message => message.OccurredOn)
            .ThenBy(message => message.Id)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var message in pending)
        {
            try
            {
                var messageType = Type.GetType(message.Type)
                    ?? throw new InvalidOperationException($"Unknown outbox message type '{message.Type}'.");

                var payload = JsonSerializer.Deserialize(message.Payload, messageType, EfOutbox<TContext>.Json)
                    ?? throw new InvalidOperationException("The outbox payload is empty.");

                await publisher.Publish(payload, messageType, cancellationToken);
                message.MarkProcessed(clock.GetUtcNow());
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                message.MarkFailed(exception.Message, clock.GetUtcNow(), Backoff(message.Attempts));
                LogPublishFailed(logger, message.Id, exception);
            }
        }

        if (pending.Count > 0)
        {
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static TimeSpan Backoff(int attempts) =>
        TimeSpan.FromSeconds(Math.Min(60, Math.Pow(2, Math.Min(attempts + 1, 6))));

    [LoggerMessage(Level = LogLevel.Error, Message = "The outbox dispatch loop failed. It will retry.")]
    private static partial void LogLoopFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Outbox message {MessageId} could not be published.")]
    private static partial void LogPublishFailed(ILogger logger, Guid messageId, Exception exception);
}
