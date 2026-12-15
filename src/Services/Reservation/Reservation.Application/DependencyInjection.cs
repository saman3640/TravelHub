using BuildingBlocks.Application.Logging;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Validation;
using FluentValidation;
using Reservation.Application.Abstractions;
using Reservation.Application.Views;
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

        // Replaced by the API with a real transport. A test host keeps this one.
        services.AddScoped<IReservationNotifier, NoOpReservationNotifier>();

        // Replaced by Infrastructure when Search:Enabled is true.
        services.AddScoped<IReservationSearchIndex, NullReservationSearchIndex>();

        return services;
    }
}
