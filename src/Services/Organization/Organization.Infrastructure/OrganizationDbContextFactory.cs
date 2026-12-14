using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Organization.Infrastructure;

/// <summary>
/// Used only by <c>dotnet ef</c> at design time. The API host supplies the real
/// connection string at runtime, so no password is needed to create a migration.
/// </summary>
public sealed class OrganizationDbContextFactory : IDesignTimeDbContextFactory<OrganizationDbContext>
{
    public OrganizationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("TRAVELHUB_ORGANIZATION_DB")
            ?? "Host=localhost;Port=5432;Database=travelhub_organization;Username=travelhub;Password=travelhub";

        var options = new DbContextOptionsBuilder<OrganizationDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new OrganizationDbContext(options);
    }
}
