using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Messaging.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Wallet.Application.Abstractions;
using Wallet.Infrastructure.Payments;
using Wallet.Infrastructure.Persistence;

namespace Wallet.Infrastructure;

public static class WalletPersistenceExtensions
{
    public const string ConnectionStringName = "Wallet";

    public static IServiceCollection AddWalletPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing. Set ConnectionStrings__{ConnectionStringName}.");

        services.AddDbContext<WalletDbContext>(options => options.UseWalletDatabase(connectionString));
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<IIdempotencyStore, EfIdempotencyStore>();
        services.AddScoped<IPaymentProvider, SimulatedPaymentProvider>();

        // Outbox: events are written in the same transaction as the aggregate and
        // published from the table by a background dispatcher.
        services.AddScoped<IIntegrationEventOutbox, EfOutbox<WalletDbContext>>();
        services.AddHostedService<OutboxDispatcher<WalletDbContext>>();

        return services;
    }

    /// <summary>Service-specific migration history so the services can share one database in tests.</summary>
    public static DbContextOptionsBuilder UseWalletDatabase(
        this DbContextOptionsBuilder builder,
        string connectionString) =>
        builder.UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__wallet_migrations"));
}
