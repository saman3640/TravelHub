using Microsoft.AspNetCore.SignalR;
using Reservation.Application.Abstractions;
using Reservation.Application.Views;

namespace Reservation.Api.Realtime;

public sealed class SignalRReservationNotifier(IHubContext<ReservationHub> hub) : IReservationNotifier
{
    public Task StatusChangedAsync(
        Guid tenantId,
        ReservationView reservation,
        CancellationToken cancellationToken) =>
        hub.Clients
            .Group(ReservationHub.Group(tenantId))
            .SendAsync("reservationChanged", reservation, cancellationToken);
}
