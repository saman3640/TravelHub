using BuildingBlocks.Messaging.Inbox;
using Microsoft.EntityFrameworkCore;
using ReservationAggregate = TravelHub.Reservation.Domain.Aggregates.Reservation;

namespace Reservation.Infrastructure;

/// <summary>Own database for reservations.</summary>
public sealed class ReservationDbContext(DbContextOptions<ReservationDbContext> options) : DbContext(options)
{
    public DbSet<ReservationAggregate> Reservations => Set<ReservationAggregate>();

    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ReservationDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new InboxMessageConfiguration());
    }
}
