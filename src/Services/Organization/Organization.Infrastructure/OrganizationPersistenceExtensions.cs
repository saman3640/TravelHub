using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Organization.Application.Abstractions;
using Organization.Infrastructure.Persistence;

namespace Organization.Infrastructure;

public static class OrganizationPersistenceExtensions
{
    public const string ConnectionStringName = "Organization";

    public static IServiceCollection AddOrganizationPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException(
                $"Connection string '{ConnectionStringName}' is missing. Set ConnectionStrings__{ConnectionStringName}.");

        services.AddDbContext<OrganizationDbContext>(options => options.UseOrganizationDatabase(connectionString));
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<IGsaRepository, GsaRepository>();

        return services;
    }

    /// <summary>
    /// One place decides provider options. The service-specific history table lets
    /// all three services share one database on a developer machine or in a test run.
    /// </summary>
    public static DbContextOptionsBuilder UseOrganizationDatabase(
        this DbContextOptionsBuilder builder,
        string connectionString) =>
        builder.UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__organization_migrations"));
}
