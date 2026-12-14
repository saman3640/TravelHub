using BuildingBlocks.Domain.Exceptions;
using TravelHub.Reservation.Domain.Aggregates;
using TravelHub.Reservation.Domain.Ids;
using ReservationAggregate = TravelHub.Reservation.Domain.Aggregates.Reservation;

namespace Reservation.Api.Persistence;

public interface IReservationRepository
{
    void Add(ReservationAggregate reservation);

    /// <summary>Throws <c>reservation.not_found</c> when the reservation does not exist.</summary>
    ReservationAggregate GetById(ReservationId id);

    IReadOnlyList<ReservationAggregate> ListAll(Guid? tenantId, string? status);
}

public sealed class InMemoryReservationRepository : IReservationRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<ReservationId, ReservationAggregate> _reservations = [];

    public void Add(ReservationAggregate reservation)
    {
        lock (_gate)
        {
            if (_reservations.Values.Any(existing =>
                existing.Code == reservation.Code && existing.TenantId == reservation.TenantId))
            {
                throw DomainException.Create(
                    "reservation.code_duplicate",
                    $"The tenant already has a reservation with code '{reservation.Code}'.");
            }

            _reservations.Add(reservation.Id, reservation);
        }
    }

    public ReservationAggregate GetById(ReservationId id)
    {
        lock (_gate)
        {
            return _reservations.TryGetValue(id, out var reservation)
                ? reservation
                : throw DomainException.Create("reservation.not_found", $"Reservation '{id}' does not exist.");
        }
    }

    public IReadOnlyList<ReservationAggregate> ListAll(Guid? tenantId, string? status)
    {
        lock (_gate)
        {
            return _reservations.Values
                .Where(reservation => tenantId is null || reservation.TenantId == tenantId)
                .Where(reservation => string.IsNullOrWhiteSpace(status)
                    || string.Equals(reservation.Status.ToString(), status, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(reservation => reservation.Code, StringComparer.Ordinal)
                .ToList();
        }
    }
}
