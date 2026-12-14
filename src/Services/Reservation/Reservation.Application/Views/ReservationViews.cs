using ReservationAggregate = TravelHub.Reservation.Domain.Aggregates.Reservation;
using TravelHub.Reservation.Domain.Entities;

namespace Reservation.Application.Views;

public sealed record ReservationItemView(
    Guid Id,
    string Description,
    DateTimeOffset Start,
    DateTimeOffset End,
    decimal Amount,
    string Currency)
{
    public static ReservationItemView From(ReservationItem item) => new(
        item.Id.Value,
        item.Description,
        item.Period.Start,
        item.Period.End,
        item.Price.Amount,
        item.Price.Currency.Code);
}

public sealed record ReservationView(
    Guid Id,
    Guid TenantId,
    string Code,
    string CustomerEmail,
    string Status,
    decimal TotalAmount,
    string Currency,
    string? ProviderReference,
    string? FailureReason,
    IReadOnlyList<ReservationItemView> Items)
{
    public static ReservationView From(ReservationAggregate reservation) => new(
        reservation.Id.Value,
        reservation.TenantId,
        reservation.Code,
        reservation.CustomerEmail,
        reservation.Status.ToString(),
        reservation.TotalPrice.Amount,
        reservation.TotalPrice.Currency.Code,
        reservation.ProviderReference,
        reservation.FailureReason,
        reservation.Items.Select(ReservationItemView.From).ToList());
}
