using BuildingBlocks.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using TravelHub.Wallet.Domain.Enums;
using Wallet.Infrastructure;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// Real PostgreSQL, real transactions. Two users change one wallet at the same time;
/// the xmin check must reject the second write instead of losing an update.
/// </summary>
[Collection(PostgresTestGroup.Name)]
public sealed class WalletConcurrencyTests(PostgresFixture postgres)
{
    private WalletDbContext NewContext()
    {
        var builder = new DbContextOptionsBuilder<WalletDbContext>();
        builder.UseWalletDatabase(postgres.ConnectionString);

        return new WalletDbContext(builder.Options);
    }

    [PostgresFact]
    public async Task Given_two_contexts_read_one_wallet_When_both_save_Then_the_second_write_is_rejected()
    {
        var wallet = WalletAggregate.Create(Guid.NewGuid(), WalletOwnerType.Tenant, Currency.USD, TimeProvider.System);

        await using (var seed = NewContext())
        {
            seed.Wallets.Add(wallet);
            await seed.SaveChangesAsync();
        }

        await using (var deposit = NewContext())
        {
            var funded = await deposit.Wallets.FirstAsync(candidate => candidate.Id == wallet.Id);
            funded.Deposit(Money.Of(100m, Currency.USD), "deposit:concurrency-1", TimeProvider.System);
            await deposit.SaveChangesAsync();
        }

        await using var first = NewContext();
        await using var second = NewContext();

        var firstCopy = await first.Wallets.FirstAsync(candidate => candidate.Id == wallet.Id);
        var secondCopy = await second.Wallets.FirstAsync(candidate => candidate.Id == wallet.Id);

        firstCopy.Deposit(Money.Of(10m, Currency.USD), "deposit:concurrency-2", TimeProvider.System);
        await first.SaveChangesAsync();

        secondCopy.Deposit(Money.Of(20m, Currency.USD), "deposit:concurrency-3", TimeProvider.System);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        await using var check = NewContext();
        var stored = await check.Wallets.FirstAsync(candidate => candidate.Id == wallet.Id);
        Assert.Equal(110m, stored.Available.Amount);
    }
}
