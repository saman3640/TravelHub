using System.Security.Claims;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using BuildingBlocks.Contracts;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Http.HttpResults;
using Reservation.Api.Contracts;
using Reservation.Application.Commands;
using Reservation.Application.Queries;
using Reservation.Application.Views;

namespace Reservation.Api.Endpoints;

/// <summary>
/// A permission guards who may call. The tenant scope keeps a tenant user inside its
/// own data. A platform operator passes a tenant in the query or sees all.
/// </summary>
public static class ReservationEndpoints
{
    public static IEndpointRouteBuilder MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var reservations = app.MapGroup("/api/reservations")
            .WithTags("Reservations")
            .RequireAuthorization(Permissions.ReservationRead);

        reservations.MapPost("/", Create)
            .RequireAuthorization(Permissions.ReservationCreate)
            .WithName("CreateReservation");
        reservations.MapGet("/", List).WithName("ListReservations");
        reservations.MapGet("/search", Search).WithName("SearchReservations");
        reservations.MapGet("/{reservationId:guid}", Get).WithName("GetReservation");
        reservations.MapPost("/{reservationId:guid}/confirm", Confirm).WithName("ConfirmReservation");
        reservations.MapPost("/{reservationId:guid}/cancel", Cancel).WithName("CancelReservation");
        reservations.MapPost("/{reservationId:guid}/fail", Fail).WithName("FailReservation");

        return app;
    }

    private static async Task<Created<ReservationView>> Create(
        CreateReservationRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        // A tenant user may create only inside its own tenant. A platform operator
        // keeps the tenant from the body.
        var tenantId = user.Resolve(request.TenantId)
            ?? throw new InvalidOperationException("A reservation needs a tenant.");

        var view = await sender.SendAsync(request.ToCommand(tenantId), cancellationToken);

        return TypedResults.Created($"/api/reservations/{view.Id}", view);
    }

    private static async Task<Ok<PagedResult<ReservationView>>> List(
        ClaimsPrincipal user,
        Guid? tenantId,
        string? status,
        ISender sender,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        TypedResults.Ok(await sender.SendAsync(
            new ListReservationsQuery(user.Resolve(tenantId), status, page, pageSize),
            cancellationToken));

    private static async Task<Ok<IReadOnlyList<ReservationSearchDocument>>> Search(
        ClaimsPrincipal user,
        string? q,
        Guid? tenantId,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(
            new SearchReservationsQuery(user.Resolve(tenantId), q),
            cancellationToken));

    private static async Task<Ok<ReservationView>> Get(
        Guid reservationId,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(
            new GetReservationQuery(reservationId, user.Resolve(null)),
            cancellationToken));

    private static async Task<Ok<ReservationView>> Confirm(
        Guid reservationId,
        ConfirmReservationRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(
            request.ToCommand(reservationId, user.Resolve(null)),
            cancellationToken));

    private static async Task<Ok<ReservationView>> Cancel(
        Guid reservationId,
        ReservationReasonRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(
            request.ToCancelCommand(reservationId, user.Resolve(null)),
            cancellationToken));

    private static async Task<Ok<ReservationView>> Fail(
        Guid reservationId,
        ReservationReasonRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(
            request.ToFailCommand(reservationId, user.Resolve(null)),
            cancellationToken));
}
