using BuildingBlocks.Application.Messaging;
using Reservation.Application.Views;

namespace Reservation.Application.Commands;

/// <summary>One requested item. Application decides the domain type; HTTP does not build entities.</summary>
public sealed record ReservationItemInput(
    string Description,
    DateTimeOffset Start,
    DateTimeOffset End,
    decimal Amount,
    string Currency);

public sealed record CreateReservationCommand(
    Guid TenantId,
    string Code,
    string CustomerEmail,
    IReadOnlyList<ReservationItemInput> Items) : ICommand<ReservationView>;

/// <summary>
/// TenantId is the scope of the caller, not a route value. A null value means a
/// platform operator. The handler turns a mismatch into 404 before any change.
/// </summary>
public sealed record ConfirmReservationCommand(
    Guid ReservationId,
    string ProviderReference,
    Guid? TenantId = null) : ICommand<ReservationView>;

public sealed record CancelReservationCommand(
    Guid ReservationId,
    string Reason,
    Guid? TenantId = null) : ICommand<ReservationView>;

public sealed record FailReservationCommand(
    Guid ReservationId,
    string Reason,
    Guid? TenantId = null) : ICommand<ReservationView>;
