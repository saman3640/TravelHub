using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuildingBlocks.Messaging.Outbox;

public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");

        builder.HasKey(message => message.Id);
        builder.Property(message => message.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(message => message.OccurredOn).HasColumnName("occurred_on").IsRequired();
        builder.Property(message => message.Type).HasColumnName("type").HasMaxLength(512).IsRequired();
        builder.Property(message => message.Payload).HasColumnName("payload").IsRequired();
        builder.Property(message => message.ProcessedOn).HasColumnName("processed_on");
        builder.Property(message => message.Attempts).HasColumnName("attempts").IsRequired();
        builder.Property(message => message.NextAttemptOn).HasColumnName("next_attempt_on").IsRequired();
        builder.Property(message => message.Error).HasColumnName("error").HasMaxLength(1024);

        // The dispatcher asks for pending rows on every poll.
        builder.HasIndex(message => new { message.ProcessedOn, message.NextAttemptOn })
            .HasDatabaseName("ix_outbox_messages_pending");
    }
}
