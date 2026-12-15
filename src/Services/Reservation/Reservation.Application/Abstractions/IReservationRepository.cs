using ReservationAggregate = TravelHub.Reservation.Domain.Aggregates.Reservation;
using TravelHub.Reservation.Domain.Ids;

namespace Reservation.Application.Abstractions;

public interface IReservationRepository
{
    Task AddAsync(ReservationAggregate reservation, CancellationToken cancellationToken);

    /// <summary>Throws <c>reservation.not_found</c> when the reservation does not exist.</summary>
    Task<ReservationAggregate> GetByIdAsync(ReservationId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReservationAggregate>> ListAllAsync(Guid? tenantId, string? status, CancellationToken cancellationToken);

    /// <summary>The business code is unique per tenant in practice; returns null when nothing matches.</summary>
    Task<ReservationAggregate?> FindByCodeAsync(Guid tenantId, string code, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
