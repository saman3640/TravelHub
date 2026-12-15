using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuildingBlocks.Messaging.Inbox;

public sealed class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("inbox_messages");

        builder.HasKey(message => new { message.MessageId, message.Consumer });
        builder.Property(message => message.MessageId).HasColumnName("message_id").ValueGeneratedNever();
        builder.Property(message => message.Consumer).HasColumnName("consumer").HasMaxLength(256).ValueGeneratedNever();
        builder.Property(message => message.ProcessedOn).HasColumnName("processed_on").IsRequired();
    }
}
