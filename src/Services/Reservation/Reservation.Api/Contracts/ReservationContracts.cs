using System.ComponentModel.DataAnnotations;
using BuildingBlocks.Domain.ValueObjects;
using ReservationAggregate = TravelHub.Reservation.Domain.Aggregates.Reservation;

namespace Reservation.Api.Contracts;

public sealed record ReservationItemRequest(
    [property: Required, StringLength(256)] string Description,
    [property: Required] DateTimeOffset Start,
    [property: Required] DateTimeOffset End,
    [property: Range(typeof(decimal), "0.0001", "99999999999999.9999")] decimal Amount,
    [property: Required, StringLength(3, MinimumLength = 3)] string Currency);

public sealed record CreateReservationRequest(
    [property: Required] Guid TenantId,
    [property: Required, StringLength(32)] string Code,
    [property: Required, StringLength(256), EmailAddress] string CustomerEmail,
    [property: Required, MinLength(1)] IReadOnlyList<ReservationItemRequest> Items);

public sealed record ConfirmReservationRequest(
    [property: Required, StringLength(64)] string ProviderReference);

public sealed record ReservationReasonRequest(
    [property: Required, StringLength(512)] string Reason);

public sealed record ReservationItemResponse(
    Guid Id,
    string Description,
    DateTimeOffset Start,
    DateTimeOffset End,
    decimal Amount,
    string Currency);

public sealed record ReservationResponse(
    Guid Id,
    Guid TenantId,
    string Code,
    string CustomerEmail,
    string Status,
    decimal TotalAmount,
    string Currency,
    string? ProviderReference,
    string? FailureReason,
    IReadOnlyList<ReservationItemResponse> Items)
{
    public static ReservationResponse From(ReservationAggregate reservation) => new(
        reservation.Id.Value,
        reservation.TenantId,
        reservation.Code,
        reservation.CustomerEmail,
        reservation.Status.ToString(),
        reservation.TotalPrice.Amount,
        reservation.TotalPrice.Currency.Code,
        reservation.ProviderReference,
        reservation.FailureReason,
        reservation.Items
            .Select(item => new ReservationItemResponse(
                item.Id.Value,
                item.Description,
                item.Period.Start,
                item.Period.End,
                item.Price.Amount,
                item.Price.Currency.Code))
            .ToList());
}
