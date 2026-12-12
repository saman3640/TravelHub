using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.ValueObjects;
using BuildingBlocks.Testing;
using TravelHub.Reservation.Domain.Aggregates;
using TravelHub.Reservation.Domain.Entities;
using TravelHub.Reservation.Domain.Enums;
using TravelHub.Reservation.Domain.Events;
using TravelHub.Reservation.Domain.ValueObjects;

namespace Reservation.UnitTests;

public class ReservationTests
{
    private static readonly TimeProvider Clock = new TestTimeProvider();

    private static ReservationItem Item(decimal price, string description = "THR-IKA flight") =>
        ReservationItem.Create(
            description,
            DateRange.Create(
                new DateTimeOffset(2027, 3, 1, 8, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2027, 3, 1, 10, 0, 0, TimeSpan.Zero)),
            Money.Of(price, Currency.IRR));

    private static TravelHub.Reservation.Domain.Aggregates.Reservation Request(params ReservationItem[] items) =>
        TravelHub.Reservation.Domain.Aggregates.Reservation.Request(
            Guid.NewGuid(),
            "RSV-1001",
            "customer@example.com",
            items,
            Clock);

    [Fact]
    public void A_request_starts_pending_and_sums_the_item_prices()
    {
        var reservation = Request(Item(1_000m), Item(500m));

        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Equal(Money.Of(1_500m, Currency.IRR), reservation.TotalPrice);
        Assert.IsType<ReservationRequested>(Assert.Single(reservation.DomainEvents));
    }

    [Fact]
    public void A_reservation_without_items_is_rejected()
    {
        var error = Assert.Throws<DomainException>(() => Request());

        Assert.Equal("reservation.items_required", error.Code);
    }

    [Fact]
    public void Items_with_different_currencies_are_rejected()
    {
        var usdItem = ReservationItem.Create(
            "Hotel",
            DateRange.Create(
                new DateTimeOffset(2027, 3, 1, 0, 0, 0, TimeSpan.Zero),
                new DateTimeOffset(2027, 3, 2, 0, 0, 0, TimeSpan.Zero)),
            Money.Of(10m, Currency.USD));

        var error = Assert.Throws<DomainException>(() => Request(Item(1_000m), usdItem));

        Assert.Equal("money.currency_mismatch", error.Code);
    }

    [Fact]
    public void Confirming_needs_a_provider_reference()
    {
        var reservation = Request(Item(1_000m));

        var error = Assert.Throws<DomainException>(() => reservation.MarkConfirmed("  ", Clock));

        Assert.Equal("reservation.provider_reference_required", error.Code);
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
    }

    [Fact]
    public void A_confirmed_reservation_cannot_be_cancelled()
    {
        var reservation = Request(Item(1_000m));
        reservation.MarkConfirmed("PROV-1", Clock);
        reservation.ClearDomainEvents();

        var error = Assert.Throws<DomainException>(() => reservation.Cancel("changed my mind", Clock));

        Assert.Equal("reservation.invalid_transition", error.Code);
        Assert.Equal(ReservationStatus.Confirmed, reservation.Status);
        Assert.Empty(reservation.DomainEvents);
    }

    [Fact]
    public void Cancelling_needs_a_reason()
    {
        var reservation = Request(Item(1_000m));

        var error = Assert.Throws<DomainException>(() => reservation.Cancel("", Clock));

        Assert.Equal("reservation.reason_required", error.Code);
    }

    [Fact]
    public void A_failed_reservation_keeps_the_reason()
    {
        var reservation = Request(Item(1_000m));
        reservation.ClearDomainEvents();

        reservation.MarkFailed("provider timeout", Clock);

        Assert.Equal(ReservationStatus.Failed, reservation.Status);
        Assert.Equal("provider timeout", reservation.FailureReason);
        Assert.IsType<ReservationFailed>(Assert.Single(reservation.DomainEvents));
    }

    [Fact]
    public void Items_cannot_be_added_after_the_request()
    {
        var reservation = Request(Item(1_000m));

        // Items is a read-only view; there is no Add method on the aggregate.
        Assert.IsAssignableFrom<IReadOnlyCollection<ReservationItem>>(reservation.Items);
        Assert.Single(reservation.Items);
        Assert.DoesNotContain(
            typeof(TravelHub.Reservation.Domain.Aggregates.Reservation).GetMethods(),
            method => method.Name.Contains("AddItem", StringComparison.Ordinal));
    }

    [Fact]
    public void A_date_range_must_end_after_it_starts()
    {
        var start = new DateTimeOffset(2027, 3, 1, 8, 0, 0, TimeSpan.Zero);

        var error = Assert.Throws<DomainException>(() => DateRange.Create(start, start));

        Assert.Equal("date_range.invalid", error.Code);
    }
}

public class MoneyTests
{
    [Fact]
    public void A_negative_amount_is_rejected()
    {
        var error = Assert.Throws<DomainException>(() => Money.Of(-1m, Currency.IRR));

        Assert.Equal("money.negative_amount", error.Code);
    }

    [Fact]
    public void An_amount_with_more_than_four_decimals_is_rejected()
    {
        var error = Assert.Throws<DomainException>(() => Money.Of(1.00001m, Currency.IRR));

        Assert.Equal("money.invalid_scale", error.Code);
    }

    [Fact]
    public void Amounts_of_different_currencies_cannot_be_added()
    {
        var error = Assert.Throws<DomainException>(
            () => Money.Of(1m, Currency.IRR).Add(Money.Of(1m, Currency.USD)));

        Assert.Equal("money.currency_mismatch", error.Code);
    }

    [Fact]
    public void Subtraction_below_zero_is_rejected()
    {
        var error = Assert.Throws<DomainException>(
            () => Money.Of(1m, Currency.IRR).Subtract(Money.Of(2m, Currency.IRR)));

        Assert.Equal("money.negative_result", error.Code);
    }

    [Fact]
    public void Currency_codes_are_case_insensitive()
    {
        Assert.Equal(Currency.From("usd"), Currency.From("USD"));
        Assert.NotEqual(Currency.USD, Currency.EUR);
    }
}
