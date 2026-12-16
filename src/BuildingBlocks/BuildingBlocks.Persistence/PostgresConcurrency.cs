using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BuildingBlocks.Persistence;

public static class PostgresConcurrency
{
    /// <summary>
    /// PostgreSQL keeps a transaction id in the hidden <c>xmin</c> column of every row.
    /// Using it as the concurrency token means no extra column and no trigger: an UPDATE
    /// that targets an old xmin changes zero rows and EF Core raises DbUpdateConcurrencyException.
    /// </summary>
    public static void UseXminAsConcurrencyToken(this EntityTypeBuilder builder) =>
        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();
}
