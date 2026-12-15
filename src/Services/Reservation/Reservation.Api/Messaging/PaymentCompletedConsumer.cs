using BuildingBlocks.Contracts;
using BuildingBlocks.Observability;
using MassTransit;
using Reservation.Application.Abstractions;
using Reservation.Application.Handlers;
using Reservation.Application.Views;
using TravelHub.Reservation.Domain.Enums;

namespace Reservation.Api.Messaging;

/// <summary>
/// Confirms the pending reservation that matches the payment reference. The inbox filter
/// in front of this consumer drops a redelivered message, and the status check keeps a
/// second different message from confirming an already confirmed reservation.
/// </summary>
public sealed class PaymentCompletedConsumer(
    IReservationRepository repository,
    IReservationNotifier notifier,
    IReservationSearchIndex search,
    TimeProvider clock) : IConsumer<PaymentCompletedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<PaymentCompletedIntegrationEvent> context)
    {
        var message = context.Message;

        if (string.IsNullOrWhiteSpace(message.Reference))
        {
            return;
        }

        var reservation = await repository.FindByCodeAsync(
            message.TenantId,
            message.Reference.Trim(),
            context.CancellationToken);

        if (reservation is null || reservation.Status != ReservationStatus.Pending)
        {
            return;
        }

        using var activity = TravelHubDiagnostics.ActivitySource.StartActivity("payment.completed.apply");
        activity?.SetTag("reservation.id", reservation.Id.Value);
        activity?.SetTag("tenant.id", reservation.TenantId);

        reservation.MarkConfirmed(message.ProviderReference, clock);
        await repository.SaveChangesAsync(context.CancellationToken);
        TravelHubMetrics.PaymentsCompleted.Add(1, new KeyValuePair<string, object?>("tenant.id", reservation.TenantId));

        await search.IndexAsync(reservation.ToSearchDocument(), context.CancellationToken);

        var view = ReservationView.From(reservation);
        await notifier.StatusChangedAsync(reservation.TenantId, view, context.CancellationToken);
    }
}
