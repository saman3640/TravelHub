using BuildingBlocks.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelHub.Reservation.Domain.Ids;
using ReservationAggregate = TravelHub.Reservation.Domain.Aggregates.Reservation;

namespace Reservation.Infrastructure.Configurations;

public sealed class ReservationConfiguration : IEntityTypeConfiguration<ReservationAggregate>
{
    public void Configure(EntityTypeBuilder<ReservationAggregate> builder)
    {
        builder.ToTable("reservations");

        builder.Property(reservation => reservation.Id)
            .HasConversion(id => id.Value, value => new ReservationId(value))
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(reservation => reservation.TenantId).HasColumnName("tenant_id").IsRequired();
        builder.Property(reservation => reservation.Code).HasColumnName("code").HasMaxLength(32).IsRequired();
        builder.Property(reservation => reservation.CustomerEmail).HasColumnName("customer_email").HasMaxLength(256).IsRequired();
        builder.Property(reservation => reservation.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(reservation => reservation.ProviderReference).HasColumnName("provider_reference").HasMaxLength(64);
        builder.Property(reservation => reservation.FailureReason).HasColumnName("failure_reason").HasMaxLength(512);

        builder.OwnsOne(reservation => reservation.TotalPrice, money =>
        {
            money.Property(value => value.Amount).HasAmountPrecision("total_amount");
            money.Property(value => value.Currency).HasCurrencyConversion("total_currency");
        });

        builder.OwnsMany(reservation => reservation.Items, items =>
        {
            items.ToTable("reservation_items");
            items.WithOwner().HasForeignKey("reservation_id");

            items.Property(item => item.Id)
                .HasConversion(id => id.Value, value => new ReservationItemId(value))
                .HasColumnName("id")
                .ValueGeneratedNever();

            items.HasKey(item => item.Id);
            items.Property(item => item.Description).HasColumnName("description").HasMaxLength(256).IsRequired();

            items.OwnsOne(item => item.Period, period =>
            {
                period.Property(value => value.Start).HasColumnName("period_start").IsRequired();
                period.Property(value => value.End).HasColumnName("period_end").IsRequired();
            });

            items.OwnsOne(item => item.Price, money =>
            {
                money.Property(value => value.Amount).HasAmountPrecision("price_amount");
                money.Property(value => value.Currency).HasCurrencyConversion("price_currency");
            });
        });

        // A tenant may not have two reservations with the same code.
        builder.HasIndex(reservation => new { reservation.TenantId, reservation.Code })
            .IsUnique()
            .HasDatabaseName("ux_reservations_tenant_code");

        builder.HasIndex(reservation => new { reservation.TenantId, reservation.Status })
            .HasDatabaseName("ix_reservations_tenant_status");

        builder.Ignore(reservation => reservation.DomainEvents);
        builder.Ignore(reservation => reservation.Version);
        builder.Ignore(reservation => reservation.RowVersion);
    }
}
