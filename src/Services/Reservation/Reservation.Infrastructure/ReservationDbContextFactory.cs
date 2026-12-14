using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Reservation.Infrastructure;

/// <summary>Design-time factory for <c>dotnet ef</c>. No runtime dependency.</summary>
public sealed class ReservationDbContextFactory : IDesignTimeDbContextFactory<ReservationDbContext>
{
    public ReservationDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("TRAVELHUB_RESERVATION_DB")
            ?? "Host=localhost;Port=5432;Database=travelhub_reservation;Username=travelhub;Password=travelhub";

        var options = new DbContextOptionsBuilder<ReservationDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new ReservationDbContext(options);
    }
}
