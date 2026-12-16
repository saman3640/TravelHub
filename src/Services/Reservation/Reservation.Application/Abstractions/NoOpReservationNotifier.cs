using Reservation.Application.Views;

namespace Reservation.Application.Abstractions;

/// <summary>Default: the transport is not installed in this host.</summary>
public sealed class NoOpReservationNotifier : IReservationNotifier
{
    public Task StatusChangedAsync(
        Guid tenantId,
        ReservationView reservation,
        CancellationToken cancellationToken) => Task.CompletedTask;
}
