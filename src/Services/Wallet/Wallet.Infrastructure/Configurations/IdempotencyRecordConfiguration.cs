using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelHub.Wallet.Domain.Entities;
using TravelHub.Wallet.Domain.Ids;

namespace Wallet.Infrastructure.Configurations;

public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
{
    public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
    {
        builder.ToTable("idempotency_records");

        builder.Property(record => record.Id)
            .HasConversion(id => id.Value, value => new IdempotencyRecordId(value))
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.HasKey(record => record.Id);
        builder.Property(record => record.Scope).HasColumnName("scope").HasMaxLength(64).IsRequired();
        builder.Property(record => record.Key).HasColumnName("key").HasMaxLength(128).IsRequired();
        builder.Property(record => record.RequestHash).HasColumnName("request_hash").HasMaxLength(64).IsRequired();
        builder.Property(record => record.ResponseJson).HasColumnName("response_json");
        builder.Property(record => record.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(record => record.CompletedAt).HasColumnName("completed_at");

        // The database is the referee. Two requests with the same key cannot both insert.
        builder.HasIndex(record => new { record.Scope, record.Key })
            .IsUnique()
            .HasDatabaseName("ux_idempotency_records_scope_key");

        builder.Ignore(record => record.IsComplete);
    }
}
