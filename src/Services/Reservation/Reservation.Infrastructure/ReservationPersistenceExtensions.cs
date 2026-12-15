using BuildingBlocks.Messaging.Inbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reservation.Application.Abstractions;
using Reservation.Infrastructure.Persistence;

namespace Reservation.Infrastructure;

public static class ReservationPersistenceExtensions
{
    public const string ConnectionStringName = "Reservation";

    public static IServiceCollection AddReservationPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing. Set ConnectionStrings__{ConnectionStringName}.");

        services.AddDbContext<ReservationDbContext>(options => options.UseReservationDatabase(connectionString));
        services.AddScoped<IReservationRepository, ReservationRepository>();
        services.AddScoped<IInboxStore, EfInboxStore<ReservationDbContext>>();

        return services;
    }

    /// <summary>Service-specific migration history so the three services can share one database in tests.</summary>
    public static DbContextOptionsBuilder UseReservationDatabase(
        this DbContextOptionsBuilder builder,
        string connectionString) =>
        builder.UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__reservation_migrations"));
}
