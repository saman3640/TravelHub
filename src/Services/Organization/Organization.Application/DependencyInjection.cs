using BuildingBlocks.Application.Logging;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Organization.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers handlers, validators and the two cross-cutting behaviors. The API only
    /// calls <see cref="ISender"/>, so it needs no knowledge of this list.
    /// </summary>
    public static IServiceCollection AddOrganizationApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddValidatorsFromAssembly(assembly);
        services.AddMessaging(assembly);

        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
