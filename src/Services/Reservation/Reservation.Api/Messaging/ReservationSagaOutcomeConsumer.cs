using BuildingBlocks.Contracts;
using MassTransit;
using Reservation.Application.Abstractions;
using Reservation.Application.Handlers;
using Reservation.Application.Views;
using TravelHub.Reservation.Domain.Enums;
using TravelHub.Reservation.Domain.Ids;

namespace Reservation.Api.Messaging;

/// <summary>
/// Applies the saga outcome to the Reservation aggregate. The status check makes this
/// consumer safe when the same outcome arrives twice.
/// </summary>
public sealed class ReservationSagaOutcomeConsumer(
    IReservationRepository repository,
    IReservationNotifier notifier,
    IReservationSearchIndex search,
    TimeProvider clock) :
    IConsumer<ReservationConfirmedIntegrationEvent>,
    IConsumer<ReservationFailedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<ReservationConfirmedIntegrationEvent> context)
    {
        var reservation = await repository.GetByIdAsync(
            new ReservationId(context.Message.ReservationId),
            context.CancellationToken);

        if (reservation.Status != ReservationStatus.Pending)
        {
            return;
        }

        reservation.MarkConfirmed(context.Message.ProviderReference, clock);
        await repository.SaveChangesAsync(context.CancellationToken);
        await search.IndexAsync(reservation.ToSearchDocument(), context.CancellationToken);

        var view = ReservationView.From(reservation);
        await notifier.StatusChangedAsync(reservation.TenantId, view, context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<ReservationFailedIntegrationEvent> context)
    {
        var reservation = await repository.GetByIdAsync(
            new ReservationId(context.Message.ReservationId),
            context.CancellationToken);

        if (reservation.Status != ReservationStatus.Pending)
        {
            return;
        }

        reservation.MarkFailed(context.Message.Reason, clock);
        await repository.SaveChangesAsync(context.CancellationToken);
        await search.IndexAsync(reservation.ToSearchDocument(), context.CancellationToken);

        var view = ReservationView.From(reservation);
        await notifier.StatusChangedAsync(reservation.TenantId, view, context.CancellationToken);
    }
}
