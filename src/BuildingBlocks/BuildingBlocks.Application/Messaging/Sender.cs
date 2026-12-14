using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Application.Messaging;

/// <summary>Sends a request to its handler. This is the only entry point the API uses.</summary>
public interface ISender
{
    Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default);
}

/// <summary>
/// A small in-process sender. No external mediator package is needed, so there is no
/// licence risk and the whole pipeline stays readable in one file.
/// </summary>
public sealed class Sender(IServiceProvider serviceProvider) : ISender
{
    private static readonly ConcurrentDictionary<Type, Type> HandlerTypes = new();

    public Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var requestType = request.GetType();
        var handlerType = HandlerTypes.GetOrAdd(
            requestType,
            type => typeof(IRequestHandler<,>).MakeGenericType(type, typeof(TResponse)));

        var handler = serviceProvider.GetService(handlerType)
            ?? throw new InvalidOperationException(
                $"No handler is registered for '{requestType.Name}'. Register the handler in the service DI.");

        var handleMethod = handlerType.GetMethod(nameof(IRequestHandler<IRequest<TResponse>, TResponse>.HandleAsync))!;

        Func<Task<TResponse>> pipeline = () =>
            (Task<TResponse>)handleMethod.Invoke(handler, [request, cancellationToken])!;

        var behaviorType = typeof(IPipelineBehavior<,>).MakeGenericType(requestType, typeof(TResponse));
        var behaviors = serviceProvider.GetServices(behaviorType).Reverse().ToList();

        foreach (var behavior in behaviors)
        {
            var next = pipeline;
            var handle = behaviorType.GetMethod(nameof(IPipelineBehavior<IRequest<TResponse>, TResponse>.HandleAsync))!;
            pipeline = () => (Task<TResponse>)handle.Invoke(behavior, [request, next, cancellationToken])!;
        }

        return pipeline();
    }
}

/// <summary>
/// Finds every handler and behavior in an assembly and registers it as scoped.
/// Adding a command needs no DI change.
/// </summary>
public static class MessagingRegistration
{
    public static IServiceCollection AddMessaging(this IServiceCollection services, params Assembly[] assemblies)
    {
        services.AddScoped<ISender, Sender>();

        foreach (var assembly in assemblies)
        {
            foreach (var type in assembly.GetTypes().Where(type => type is { IsAbstract: false, IsInterface: false }))
            {
                foreach (var serviceType in type.GetInterfaces().Where(IsHandlerOrBehavior))
                {
                    services.AddScoped(serviceType, type);
                }
            }
        }

        return services;
    }

    private static bool IsHandlerOrBehavior(Type type) =>
        type.IsGenericType
        && (type.GetGenericTypeDefinition() == typeof(IRequestHandler<,>)
            || type.GetGenericTypeDefinition() == typeof(IPipelineBehavior<,>));
}
