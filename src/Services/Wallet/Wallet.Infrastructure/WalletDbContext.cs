using BuildingBlocks.Messaging.Outbox;
using Microsoft.EntityFrameworkCore;
using TravelHub.Wallet.Domain.Entities;
using PaymentAggregate = TravelHub.Wallet.Domain.Aggregates.Payment;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;

namespace Wallet.Infrastructure;

/// <summary>Own database for wallet, ledger, payment and idempotency. No other service reads it.</summary>
public sealed class WalletDbContext(DbContextOptions<WalletDbContext> options) : DbContext(options)
{
    public DbSet<WalletAggregate> Wallets => Set<WalletAggregate>();

    public DbSet<PaymentAggregate> Payments => Set<PaymentAggregate>();

    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WalletDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
    }
}
