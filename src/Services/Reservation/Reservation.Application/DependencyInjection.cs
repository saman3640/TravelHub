using BuildingBlocks.Application.Logging;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Validation;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Reservation.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddReservationApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddValidatorsFromAssembly(assembly);
        services.AddMessaging(assembly);

        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
        services.AddScoped(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        return services;
    }
}
