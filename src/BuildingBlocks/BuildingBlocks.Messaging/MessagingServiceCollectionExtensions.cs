using BuildingBlocks.Messaging.Inbox;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Messaging;

public static class MessagingServiceCollectionExtensions
{
    /// <summary>
    /// Configuration key that selects the transport: RabbitMq (default), InMemory for
    /// tests, or None to leave messaging off.
    /// </summary>
    public const string TransportKey = "Messaging:Transport";

    public static IServiceCollection AddTravelHubMessaging(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator> configureConsumers)
    {
        var transport = configuration[TransportKey] ?? "RabbitMq";

        if (string.Equals(transport, "None", StringComparison.OrdinalIgnoreCase))
        {
            return services;
        }

        // The filter is open generic: MassTransit closes it over the consumed message type.
        services.AddScoped(typeof(InboxFilter<>));

        services.AddMassTransit(bus =>
        {
            configureConsumers(bus);

            // Saga timeouts need a scheduler. On RabbitMQ this uses the delayed exchange.
            bus.AddDelayedMessageScheduler();

            if (string.Equals(transport, "InMemory", StringComparison.OrdinalIgnoreCase))
            {
                bus.UsingInMemory((context, cfg) =>
                {
                    // Retry with backoff; after the last attempt the message is moved to the error queue.
                    cfg.UseMessageRetry(retry => retry.Exponential(
                        5,
                        TimeSpan.FromMilliseconds(100),
                        TimeSpan.FromSeconds(5),
                        TimeSpan.FromMilliseconds(200)));

                    cfg.UseDelayedMessageScheduler();
                    cfg.UseConsumeFilter(typeof(InboxFilter<>), context);
                    cfg.ConfigureEndpoints(context);
                });

                return;
            }

            var host = configuration["RabbitMq:Host"] ?? "localhost";
            var virtualHost = configuration["RabbitMq:VirtualHost"] ?? "/";
            var username = configuration["RabbitMq:Username"] ?? "travelhub";
            var password = configuration["RabbitMq:Password"] ?? "travelhub";

            bus.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(host, virtualHost, h =>
                {
                    h.Username(username);
                    h.Password(password);
                });

                // Retry with backoff; after the last attempt the message is moved to <queue>_error (DLQ).
                cfg.UseMessageRetry(retry => retry.Exponential(
                    5,
                    TimeSpan.FromMilliseconds(100),
                    TimeSpan.FromSeconds(5),
                    TimeSpan.FromMilliseconds(200)));

                cfg.UseDelayedMessageScheduler();
                cfg.UseConsumeFilter(typeof(InboxFilter<>), context);
                cfg.ConfigureEndpoints(context);
            });
        });

        return services;
    }
}
