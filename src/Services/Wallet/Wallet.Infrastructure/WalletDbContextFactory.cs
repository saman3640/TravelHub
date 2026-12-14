using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Wallet.Infrastructure;

/// <summary>Design-time factory for <c>dotnet ef</c>. No runtime dependency.</summary>
public sealed class WalletDbContextFactory : IDesignTimeDbContextFactory<WalletDbContext>
{
    public WalletDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("TRAVELHUB_WALLET_DB")
            ?? "Host=localhost;Port=5432;Database=travelhub_wallet;Username=travelhub;Password=travelhub";

        var options = new DbContextOptionsBuilder<WalletDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new WalletDbContext(options);
    }
}
