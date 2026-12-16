using Reservation.Application.Views;

namespace Reservation.Application.Abstractions;

/// <summary>
/// A status change must reach everyone who watches the reservation. The handler knows
/// only this interface; the transport (SignalR, WebSocket, message broker) is an
/// infrastructure choice.
/// </summary>
public interface IReservationNotifier
{
    Task StatusChangedAsync(Guid tenantId, ReservationView reservation, CancellationToken cancellationToken);
}
