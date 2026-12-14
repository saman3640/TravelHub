using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelHub.Wallet.Domain.Enums;
using TravelHub.Wallet.Domain.Ids;
using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;

namespace Wallet.Infrastructure.Configurations;

public sealed class WalletConfiguration : IEntityTypeConfiguration<WalletAggregate>
{
    public void Configure(EntityTypeBuilder<WalletAggregate> builder)
    {
        builder.ToTable("wallets");

        builder.Property(wallet => wallet.Id)
            .HasConversion(id => id.Value, value => new WalletId(value))
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(wallet => wallet.OwnerId).HasColumnName("owner_id").IsRequired();
        builder.Property(wallet => wallet.OwnerType).HasColumnName("owner_type").HasConversion<string>().HasMaxLength(16).IsRequired();

        builder.Property(wallet => wallet.Currency).HasCurrencyConversion("currency");

        // Money is not an entity: it lives in the wallet row.
        builder.OwnsOne(wallet => wallet.Available, money =>
        {
            money.Property(value => value.Amount).HasAmountPrecision("available_amount");
            money.Property(value => value.Currency).HasCurrencyConversion("available_currency");
        });

        builder.OwnsOne(wallet => wallet.Held, money =>
        {
            money.Property(value => value.Amount).HasAmountPrecision("held_amount");
            money.Property(value => value.Currency).HasCurrencyConversion("held_currency");
        });

        builder.OwnsMany(wallet => wallet.Entries, entries =>
        {
            entries.ToTable("wallet_ledger_entries");
            entries.WithOwner().HasForeignKey("wallet_id");

            entries.Property(entry => entry.Id)
                .HasConversion(id => id.Value, value => new LedgerEntryId(value))
                .HasColumnName("id")
                .ValueGeneratedNever();

            entries.HasKey(entry => entry.Id);
            entries.Property(entry => entry.Account).HasColumnName("account").HasConversion<string>().HasMaxLength(16).IsRequired();
            entries.Property(entry => entry.Type).HasColumnName("type").HasConversion<string>().HasMaxLength(8).IsRequired();
            entries.Property(entry => entry.Reference).HasColumnName("reference").HasMaxLength(128).IsRequired();
            entries.Property(entry => entry.CreatedAt).HasColumnName("created_at").IsRequired();

            entries.OwnsOne(entry => entry.Amount, money =>
            {
                money.Property(value => value.Amount).HasAmountPrecision("amount");
                money.Property(value => value.Currency).HasCurrencyConversion("amount_currency");
            });

            // Reports read the ledger by wallet, then by reference (one business operation).
            entries.HasIndex("wallet_id", "Reference").HasDatabaseName("ix_wallet_ledger_entries_wallet_reference");
        });

        // One wallet per owner and currency. A second one would split the balance.
        builder.HasIndex(wallet => new { wallet.OwnerId, wallet.OwnerType, wallet.Currency })
            .IsUnique()
            .HasDatabaseName("ux_wallets_owner_currency");

        // PostgreSQL xmin: two concurrent updates of one wallet cannot both win.
        builder.UseXminAsConcurrencyToken();

        builder.Ignore(wallet => wallet.DomainEvents);
        builder.Ignore(wallet => wallet.Version);
        builder.Ignore(wallet => wallet.RowVersion);
        builder.Ignore(wallet => wallet.Total);
    }
}
