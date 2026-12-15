using BuildingBlocks.Contracts;
using MassTransit;

namespace Reservation.Api.Sagas;

/// <summary>
/// Orchestration saga for one reservation. A database transaction cannot span
/// Reservation, Wallet and the supplier, so the saga keeps the state and asks each
/// step to act. When the supplier fails after the payment, the saga sends one refund
/// command and waits for the answer before it marks the reservation Failed.
/// </summary>
public sealed class ReservationSaga : MassTransitStateMachine<ReservationSagaState>
{
    public ReservationSaga()
    {
        InstanceState(state => state.CurrentState);

        Event(() => Submitted, eventConfig => eventConfig.CorrelateById(context => context.Message.ReservationId));
        Event(() => AvailabilityChecked, eventConfig => eventConfig.CorrelateById(context => context.Message.ReservationId));
        Event(() => AvailabilityCheckFailed, eventConfig => eventConfig.CorrelateById(context => context.Message.ReservationId));
        Event(() => PaymentAuthorized, eventConfig => eventConfig.CorrelateById(context => context.Message.ReservationId));
        Event(() => PaymentAuthorizationFailed, eventConfig => eventConfig.CorrelateById(context => context.Message.ReservationId));
        Event(() => SupplierBooked, eventConfig => eventConfig.CorrelateById(context => context.Message.ReservationId));
        Event(() => SupplierBookingFailed, eventConfig => eventConfig.CorrelateById(context => context.Message.ReservationId));
        Event(() => PaymentRefunded, eventConfig => eventConfig.CorrelateById(context => context.Message.ReservationId));

        Schedule(() => BookingTimeout, state => state.BookingTimeoutTokenId, schedule =>
        {
            schedule.Delay = TimeSpan.FromSeconds(30);
            schedule.Received = received => received.CorrelateById(context => context.Message.ReservationId);
        });

        Initially(
            When(Submitted)
                .Then(context =>
                {
                    context.Saga.TenantId = context.Message.TenantId;
                    context.Saga.Code = context.Message.Code;
                    context.Saga.Amount = context.Message.Amount;
                    context.Saga.Currency = context.Message.Currency;
                })
                .Publish(context => new CheckAvailabilityCommand(
                    context.Saga.CorrelationId,
                    context.Saga.TenantId,
                    context.Saga.Code))
                .TransitionTo(CheckingAvailability));

        During(CheckingAvailability,
            When(AvailabilityChecked)
                .Publish(context => new AuthorizePaymentCommand(
                    context.Saga.CorrelationId,
                    context.Saga.TenantId,
                    context.Saga.Amount,
                    context.Saga.Currency,
                    context.Saga.Code))
                .TransitionTo(AwaitingPayment),
            When(AvailabilityCheckFailed)
                .Then(context => context.Saga.FailureReason = context.Message.Reason)
                .Publish(context => FailedEvent(context.Saga))
                .TransitionTo(Failed));

        During(AwaitingPayment,
            When(PaymentAuthorized)
                .Then(context => context.Saga.ProviderReference = context.Message.ProviderReference)
                .Publish(context => new BookSupplierCommand(
                    context.Saga.CorrelationId,
                    context.Saga.TenantId,
                    context.Saga.Code))
                .Schedule(BookingTimeout, context => new ReservationBookingTimeout(context.Saga.CorrelationId))
                .TransitionTo(BookingSupplier),
            When(PaymentAuthorizationFailed)
                .Then(context => context.Saga.FailureReason = context.Message.Reason)
                .Publish(context => FailedEvent(context.Saga))
                .TransitionTo(Failed));

        During(BookingSupplier,
            When(SupplierBooked)
                .Then(context => context.Saga.ProviderReference = context.Message.ProviderReference)
                .Publish(context => new ReservationConfirmedIntegrationEvent(
                    Guid.NewGuid(),
                    context.Saga.CorrelationId,
                    context.Saga.TenantId,
                    context.Saga.ProviderReference!,
                    DateTimeOffset.UtcNow))
                .TransitionTo(Confirmed),
            When(SupplierBookingFailed)
                .Then(context => context.Saga.FailureReason = context.Message.Reason)
                .Publish(context => RefundCommand(context.Saga))
                .TransitionTo(Compensating),
            When(BookingTimeout.Received)
                .Then(context => context.Saga.FailureReason = "The supplier did not answer in time.")
                .Publish(context => RefundCommand(context.Saga))
                .TransitionTo(Compensating));

        // A second failure, a late booking or a duplicate booked event is ignored here,
        // so the compensation runs only once and a late event changes nothing.
        During(Compensating,
            Ignore(SupplierBookingFailed),
            Ignore(SupplierBooked),
            Ignore(BookingTimeout.Received),
            When(PaymentRefunded)
                .Publish(context => FailedEvent(context.Saga))
                .TransitionTo(Failed));

        During(Confirmed,
            Ignore(SupplierBookingFailed),
            Ignore(SupplierBooked),
            Ignore(PaymentRefunded),
            Ignore(BookingTimeout.Received));

        During(Failed,
            Ignore(SupplierBookingFailed),
            Ignore(SupplierBooked),
            Ignore(PaymentRefunded),
            Ignore(BookingTimeout.Received));
    }

    public State CheckingAvailability { get; private set; } = null!;

    public State AwaitingPayment { get; private set; } = null!;

    public State BookingSupplier { get; private set; } = null!;

    public State Compensating { get; private set; } = null!;

    public State Confirmed { get; private set; } = null!;

    public State Failed { get; private set; } = null!;

    public Event<ReservationSubmittedIntegrationEvent> Submitted { get; private set; } = null!;

    public Event<AvailabilityCheckedEvent> AvailabilityChecked { get; private set; } = null!;

    public Event<AvailabilityCheckFailedEvent> AvailabilityCheckFailed { get; private set; } = null!;

    public Event<PaymentAuthorizedEvent> PaymentAuthorized { get; private set; } = null!;

    public Event<PaymentAuthorizationFailedEvent> PaymentAuthorizationFailed { get; private set; } = null!;

    public Event<SupplierBookedEvent> SupplierBooked { get; private set; } = null!;

    public Event<SupplierBookingFailedEvent> SupplierBookingFailed { get; private set; } = null!;

    public Event<PaymentRefundedEvent> PaymentRefunded { get; private set; } = null!;

    public Schedule<ReservationSagaState, ReservationBookingTimeout> BookingTimeout { get; private set; } = null!;

    private static RefundPaymentCommand RefundCommand(ReservationSagaState state) =>
        new(state.CorrelationId, state.TenantId, state.Code, state.FailureReason ?? "Booking failed.");

    private static ReservationFailedIntegrationEvent FailedEvent(ReservationSagaState state) =>
        new(
            Guid.NewGuid(),
            state.CorrelationId,
            state.TenantId,
            state.FailureReason ?? "Reservation failed.",
            DateTimeOffset.UtcNow);
}
