using System.ComponentModel.DataAnnotations;
using Reservation.Application.Commands;

namespace Reservation.Api.Contracts;

// HTTP input shape only. Validators in Application check the details,
// so the endpoint stays a translator.

public sealed record ReservationItemRequest(
    [property: Required, StringLength(256)] string Description,
    [property: Required] DateTimeOffset Start,
    [property: Required] DateTimeOffset End,
    decimal Amount,
    [property: Required, StringLength(3, MinimumLength = 3)] string Currency);

public sealed record CreateReservationRequest(
    Guid TenantId,
    [property: Required, StringLength(32)] string Code,
    [property: Required, StringLength(256), EmailAddress] string CustomerEmail,
    [property: Required, MinLength(1)] IReadOnlyList<ReservationItemRequest> Items)
{
    public CreateReservationCommand ToCommand(Guid tenantId) => new(
        tenantId,
        Code,
        CustomerEmail,
        Items.Select(item => new ReservationItemInput(
            item.Description,
            item.Start,
            item.End,
            item.Amount,
            item.Currency)).ToList());
}

public sealed record ConfirmReservationRequest([property: Required, StringLength(64)] string ProviderReference)
{
    public ConfirmReservationCommand ToCommand(Guid reservationId, Guid? tenantId) =>
        new(reservationId, ProviderReference, tenantId);
}

public sealed record ReservationReasonRequest([property: Required, StringLength(512)] string Reason)
{
    public CancelReservationCommand ToCancelCommand(Guid reservationId, Guid? tenantId) =>
        new(reservationId, Reason, tenantId);

    public FailReservationCommand ToFailCommand(Guid reservationId, Guid? tenantId) =>
        new(reservationId, Reason, tenantId);
}
