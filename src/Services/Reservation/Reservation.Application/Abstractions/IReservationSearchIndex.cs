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

/// <summary>Used when search is off (tests, local runs).</summary>
public sealed class NullReservationSearchIndex : IReservationSearchIndex
{
    public Task IndexAsync(ReservationSearchDocument document, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task DeleteAsync(Guid reservationId, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<IReadOnlyList<ReservationSearchDocument>> SearchAsync(
        Guid? tenantId,
        string? query,
        CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<ReservationSearchDocument>>([]);
}
