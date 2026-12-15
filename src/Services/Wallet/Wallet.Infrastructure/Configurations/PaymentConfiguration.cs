using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelHub.Wallet.Domain.Ids;
using PaymentAggregate = TravelHub.Wallet.Domain.Aggregates.Payment;

namespace Wallet.Infrastructure.Configurations;

public sealed class PaymentConfiguration : IEntityTypeConfiguration<PaymentAggregate>
{
    public void Configure(EntityTypeBuilder<PaymentAggregate> builder)
    {
        builder.ToTable("payments");

        builder.Property(payment => payment.Id)
            .HasConversion(id => id.Value, value => new PaymentId(value))
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(payment => payment.TenantId).HasColumnName("tenant_id").IsRequired();
        builder.Property(payment => payment.Provider).HasColumnName("provider").HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(payment => payment.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(payment => payment.Reference).HasColumnName("reference").HasMaxLength(128);
        builder.Property(payment => payment.ProviderReference).HasColumnName("provider_reference").HasMaxLength(64);
        builder.Property(payment => payment.FailureReason).HasColumnName("failure_reason").HasMaxLength(512);

        builder.OwnsOne(payment => payment.Amount, money =>
        {
            money.Property(value => value.Amount).HasAmountPrecision("amount");
            money.Property(value => value.Currency).HasCurrencyConversion("currency");
        });

        builder.OwnsMany(payment => payment.Attempts, attempts =>
        {
            attempts.ToTable("payment_attempts");
            attempts.WithOwner().HasForeignKey("payment_id");

            attempts.Property(attempt => attempt.Id)
                .HasConversion(id => id.Value, value => new PaymentAttemptId(value))
                .HasColumnName("id")
                .ValueGeneratedNever();

            attempts.HasKey(attempt => attempt.Id);
            attempts.Property(attempt => attempt.Number).HasColumnName("number").IsRequired();
            attempts.Property(attempt => attempt.Succeeded).HasColumnName("succeeded").IsRequired();
            attempts.Property(attempt => attempt.Detail).HasColumnName("detail").HasMaxLength(512);
            attempts.Property(attempt => attempt.ProviderReference).HasColumnName("provider_reference").HasMaxLength(64);
            attempts.Property(attempt => attempt.AttemptedAt).HasColumnName("attempted_at").IsRequired();

            attempts.Ignore(attempt => attempt.Outcome);
        });

        builder.HasIndex(payment => new { payment.TenantId, payment.Status })
            .HasDatabaseName("ix_payments_tenant_status");

        builder.UseXminAsConcurrencyToken();

        builder.Ignore(payment => payment.DomainEvents);
        builder.Ignore(payment => payment.Version);
        builder.Ignore(payment => payment.RowVersion);
    }
}
