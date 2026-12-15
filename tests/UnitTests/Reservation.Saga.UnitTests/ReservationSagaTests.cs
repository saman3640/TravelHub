using BuildingBlocks.Contracts;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Reservation.Api.Sagas;

namespace Reservation.Saga.UnitTests;

/// <summary>
/// The Reservation saga on the MassTransit test harness: every path of the state
/// machine, including the refund compensation after a supplier failure and the booking
/// timeout. No broker and no database are needed.
/// </summary>
public sealed class ReservationSagaTests
{
    [Fact]
    public async Task Given_a_submitted_reservation_When_all_steps_succeed_Then_it_is_confirmed()
    {
        var (provider, harness, saga) = await StartHarnessAsync();
        await using var _ = provider;

        var reservationId = Guid.NewGuid();

        await harness.Bus.Publish(Submitted(reservationId));
        Assert.True(await harness.Published.Any<CheckAvailabilityCommand>());

        await harness.Bus.Publish(new AvailabilityCheckedEvent(reservationId));
        Assert.True(await harness.Published.Any<AuthorizePaymentCommand>());

        await harness.Bus.Publish(new PaymentAuthorizedEvent(reservationId, "PAY-1"));
        Assert.True(await harness.Published.Any<BookSupplierCommand>());

        await harness.Bus.Publish(new SupplierBookedEvent(reservationId, "SUP-1"));

        var instance = await WaitForStateAsync(saga, reservationId, saga.StateMachine.Confirmed);
        Assert.NotNull(instance);
        Assert.Equal("SUP-1", instance!.ProviderReference);
        Assert.True(await harness.Published.Any<ReservationConfirmedIntegrationEvent>());
        Assert.False(harness.Published.Select<RefundPaymentCommand>().Any());
    }

    [Fact]
    public async Task Given_a_submitted_reservation_When_availability_fails_Then_no_payment_is_requested()
    {
        var (provider, harness, saga) = await StartHarnessAsync();
        await using var _ = provider;

        var reservationId = Guid.NewGuid();

        await harness.Bus.Publish(Submitted(reservationId));
        Assert.True(await harness.Published.Any<CheckAvailabilityCommand>());

        await harness.Bus.Publish(new AvailabilityCheckFailedEvent(reservationId, "No seats left."));

        var instance = await WaitForStateAsync(saga, reservationId, saga.StateMachine.Failed);
        Assert.NotNull(instance);
        Assert.Equal("No seats left.", instance!.FailureReason);
        Assert.True(await harness.Published.Any<ReservationFailedIntegrationEvent>());
        Assert.False(harness.Published.Select<AuthorizePaymentCommand>().Any());
    }

    [Fact]
    public async Task Given_a_booked_payment_When_the_supplier_fails_Then_the_payment_is_refunded_once()
    {
        var (provider, harness, saga) = await StartHarnessAsync();
        await using var _ = provider;

        var reservationId = Guid.NewGuid();
        await AdvanceToBookingAsync(harness, reservationId);

        await harness.Bus.Publish(new SupplierBookingFailedEvent(reservationId, "Supplier is down."));
        Assert.NotNull(await WaitForStateAsync(saga, reservationId, saga.StateMachine.Compensating));

        // The supplier event arrives again while the refund is in flight: no second refund.
        await harness.Bus.Publish(new SupplierBookingFailedEvent(reservationId, "Supplier is down."));
        await Task.Delay(300);

        Assert.Equal(
            1,
            harness.Published.Select<RefundPaymentCommand>().Count(message => message.Context.Message.ReservationId == reservationId));

        await harness.Bus.Publish(new PaymentRefundedEvent(reservationId));

        var failed = await WaitForStateAsync(saga, reservationId, saga.StateMachine.Failed);
        Assert.NotNull(failed);
        Assert.True(await harness.Published.Any<ReservationFailedIntegrationEvent>());
    }

    [Fact]
    public async Task Given_a_booked_payment_When_the_supplier_does_not_answer_Then_the_timeout_starts_the_refund()
    {
        var (provider, harness, saga) = await StartHarnessAsync();
        await using var _ = provider;

        var reservationId = Guid.NewGuid();
        await AdvanceToBookingAsync(harness, reservationId);

        // The scheduled message stays 30 seconds in the queue; the test sends it directly.
        await harness.Bus.Publish(new ReservationBookingTimeout(reservationId));

        Assert.NotNull(await WaitForStateAsync(saga, reservationId, saga.StateMachine.Compensating));
        Assert.True(await harness.Published.Any<RefundPaymentCommand>());

        await harness.Bus.Publish(new PaymentRefundedEvent(reservationId));

        Assert.NotNull(await WaitForStateAsync(saga, reservationId, saga.StateMachine.Failed));
        Assert.True(await harness.Published.Any<ReservationFailedIntegrationEvent>());
    }

    [Fact]
    public async Task Given_two_reservations_When_one_fails_Then_the_other_keeps_its_own_state()
    {
        var (provider, harness, saga) = await StartHarnessAsync();
        await using var _ = provider;

        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        await AdvanceToBookingAsync(harness, first);
        await AdvanceToBookingAsync(harness, second);

        await harness.Bus.Publish(new SupplierBookingFailedEvent(first, "Supplier is down."));
        Assert.NotNull(await WaitForStateAsync(saga, first, saga.StateMachine.Compensating));

        await harness.Bus.Publish(new SupplierBookedEvent(second, "SUP-2"));

        Assert.NotNull(await WaitForStateAsync(saga, second, saga.StateMachine.Confirmed));
        Assert.NotNull(saga.Created.ContainsInState(first, saga.StateMachine, saga.StateMachine.Compensating));
    }

    private static async Task<(ServiceProvider Provider, ITestHarness Harness, ISagaStateMachineTestHarness<ReservationSaga, ReservationSagaState> Saga)>
        StartHarnessAsync()
    {
        var provider = new ServiceCollection()
            .AddMassTransitTestHarness(cfg =>
            {
                cfg.AddSagaStateMachine<ReservationSaga, ReservationSagaState>().InMemoryRepository();
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        return (provider, harness, harness.GetSagaStateMachineHarness<ReservationSaga, ReservationSagaState>());
    }

    private static async Task AdvanceToBookingAsync(ITestHarness harness, Guid reservationId)
    {
        await harness.Bus.Publish(Submitted(reservationId));
        Assert.True(await harness.Published.Any<CheckAvailabilityCommand>());

        await harness.Bus.Publish(new AvailabilityCheckedEvent(reservationId));
        Assert.True(await harness.Published.Any<AuthorizePaymentCommand>());

        await harness.Bus.Publish(new PaymentAuthorizedEvent(reservationId, "PAY-1"));
        Assert.True(await harness.Published.Any<BookSupplierCommand>());
    }

    private static ReservationSubmittedIntegrationEvent Submitted(Guid reservationId) =>
        new(Guid.NewGuid(), reservationId, Guid.NewGuid(), "SAGA-1", 100m, "USD", DateTimeOffset.UtcNow);

    /// <summary>The saga handles messages in the background; poll its state for a short time.</summary>
    private static async Task<ReservationSagaState?> WaitForStateAsync(
        ISagaStateMachineTestHarness<ReservationSaga, ReservationSagaState> saga,
        Guid reservationId,
        State state)
    {
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var instance = saga.Created.ContainsInState(reservationId, saga.StateMachine, state);

            if (instance is not null)
            {
                return instance;
            }

            await Task.Delay(100);
        }

        return null;
    }
}
