using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.Primitives;
using BuildingBlocks.Domain.ValueObjects;
using TravelHub.Reservation.Domain.Ids;
using TravelHub.Reservation.Domain.ValueObjects;

namespace TravelHub.Reservation.Domain.Entities;

/// <summary>One part of a reservation: a flight leg, a hotel night or a service.</summary>
public sealed class ReservationItem : Entity<ReservationItemId>
{
    // Required by EF Core materialization.
    private ReservationItem()
    {
    }

    private ReservationItem(ReservationItemId id, string description, DateRange period, Money price)
        : base(id)
    {
        Description = description;
        Period = period;
        Price = price;
    }

    public string Description { get; private set; } = string.Empty;

    public DateRange Period { get; private set; } = null!;

    public Money Price { get; private set; } = null!;

    public static ReservationItem Create(string? description, DateRange period, Money price)
    {
        var normalized = description?.Trim();

        if (string.IsNullOrWhiteSpace(normalized) || normalized.Length > 256)
        {
            throw DomainException.Create(
                "reservation_item.description_required",
                "A reservation item needs a description (max 256 characters).");
        }

        if (period is null)
        {
            throw DomainException.Create("reservation_item.period_required", "A reservation item needs a date range.");
        }

        if (price is null || !price.IsPositive)
        {
            throw DomainException.Create(
                "reservation_item.price_invalid",
                "A reservation item needs a positive price.");
        }

        return new ReservationItem(ReservationItemId.New(), normalized, period, price);
    }
}
