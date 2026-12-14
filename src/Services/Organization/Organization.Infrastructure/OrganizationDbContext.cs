using Microsoft.EntityFrameworkCore;
using TravelHub.Organization.Domain.Aggregates;

namespace Organization.Infrastructure;

/// <summary>
/// One database per service. This context only knows organization tables; it cannot
/// join to wallet or reservation data, so the service boundary survives at the database level.
/// </summary>
public sealed class OrganizationDbContext(DbContextOptions<OrganizationDbContext> options) : DbContext(options)
{
    public DbSet<Tenant> Tenants => Set<Tenant>();

    public DbSet<Gsa> Gsas => Set<Gsa>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrganizationDbContext).Assembly);
}
