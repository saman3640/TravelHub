using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using Microsoft.AspNetCore.Http.HttpResults;
using Reservation.Api.Contracts;
using Reservation.Application.Commands;
using Reservation.Application.Queries;
using Reservation.Application.Views;

namespace Reservation.Api.Endpoints;

public static class ReservationEndpoints
{
    public static IEndpointRouteBuilder MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var reservations = app.MapGroup("/api/reservations").WithTags("Reservations");

        reservations.MapPost("/", Create).WithName("CreateReservation");
        reservations.MapGet("/", List).WithName("ListReservations");
        reservations.MapGet("/{reservationId:guid}", Get).WithName("GetReservation");
        reservations.MapPost("/{reservationId:guid}/confirm", Confirm).WithName("ConfirmReservation");
        reservations.MapPost("/{reservationId:guid}/cancel", Cancel).WithName("CancelReservation");
        reservations.MapPost("/{reservationId:guid}/fail", Fail).WithName("FailReservation");

        return app;
    }

    private static async Task<Created<ReservationView>> Create(
        CreateReservationRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var view = await sender.SendAsync(request.ToCommand(), cancellationToken);

        return TypedResults.Created($"/api/reservations/{view.Id}", view);
    }

    private static async Task<Ok<PagedResult<ReservationView>>> List(
        ISender sender,
        Guid? tenantId = null,
        string? status = null,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default) =>
        TypedResults.Ok(await sender.SendAsync(
            new ListReservationsQuery(tenantId, status, page, pageSize),
            cancellationToken));

    private static async Task<Ok<ReservationView>> Get(
        Guid reservationId,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(new GetReservationQuery(reservationId), cancellationToken));

    private static async Task<Ok<ReservationView>> Confirm(
        Guid reservationId,
        ConfirmReservationRequest request,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(request.ToCommand(reservationId), cancellationToken));

    private static async Task<Ok<ReservationView>> Cancel(
        Guid reservationId,
        ReservationReasonRequest request,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(request.ToCancelCommand(reservationId), cancellationToken));

    private static async Task<Ok<ReservationView>> Fail(
        Guid reservationId,
        ReservationReasonRequest request,
        ISender sender,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(await sender.SendAsync(request.ToFailCommand(reservationId), cancellationToken));
}
