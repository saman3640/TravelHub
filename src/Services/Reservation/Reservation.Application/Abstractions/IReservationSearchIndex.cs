using BuildingBlocks.Contracts;

namespace Reservation.Application.Abstractions;

/// <summary>Search index for reservations. The database stays the source of truth.</summary>
public interface IReservationSearchIndex
{
    Task IndexAsync(ReservationSearchDocument document, CancellationToken cancellationToken);

    Task DeleteAsync(Guid reservationId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReservationSearchDocument>> SearchAsync(
        Guid? tenantId,
        string? query,
        CancellationToken cancellationToken);
}
