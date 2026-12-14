using BuildingBlocks.Domain.ValueObjects;
using BuildingBlocks.Web.Paging;
using BuildingBlocks.Web.Validation;
using Microsoft.AspNetCore.Http.HttpResults;
using Reservation.Api.Contracts;
using Reservation.Infrastructure.Persistence;
using ReservationAggregate = TravelHub.Reservation.Domain.Aggregates.Reservation;
using TravelHub.Reservation.Domain.Entities;
using TravelHub.Reservation.Domain.Ids;
using TravelHub.Reservation.Domain.ValueObjects;

namespace Reservation.Api.Endpoints;

public static class ReservationEndpoints
{
    public static IEndpointRouteBuilder MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var reservations = app.MapGroup("/api/reservations").WithTags("Reservations");

        reservations.MapPost("/", Create)
            .AddEndpointFilter<ValidationFilter<CreateReservationRequest>>()
            .WithName("CreateReservation")
            .WithSummary("Requests a reservation. The total price is computed by the domain.");

        reservations.MapGet("/", List)
            .WithName("ListReservations")
            .WithSummary("Lists reservations filtered by tenant and status.");

        reservations.MapGet("/{reservationId:guid}", Get)
            .WithName("GetReservation");

        reservations.MapPost("/{reservationId:guid}/confirm", Confirm)
            .AddEndpointFilter<ValidationFilter<ConfirmReservationRequest>>()
            .WithName("ConfirmReservation");

        reservations.MapPost("/{reservationId:guid}/cancel", Cancel)
            .AddEndpointFilter<ValidationFilter<ReservationReasonRequest>>()
            .WithName("CancelReservation");

        reservations.MapPost("/{reservationId:guid}/fail", Fail)
            .AddEndpointFilter<ValidationFilter<ReservationReasonRequest>>()
            .WithName("FailReservation");

        return app;
    }

    private static async Task<Created<ReservationResponse>> Create(
        CreateReservationRequest request,
        IReservationRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var items = request.Items.Select(item => ReservationItem.Create(
            item.Description,
            DateRange.Create(item.Start, item.End),
            Money.Of(item.Amount, Currency.From(item.Currency))));

        var reservation = ReservationAggregate.Request(
            request.TenantId,
            request.Code,
            request.CustomerEmail,
            items,
            clock);

        await repository.AddAsync(reservation, cancellationToken);

        return TypedResults.Created($"/api/reservations/{reservation.Id.Value}", ReservationResponse.From(reservation));
    }

    private static async Task<Ok<PagedResult<ReservationResponse>>> List(
        IReservationRepository repository,
        Guid? tenantId = null,
        string? status = null,
        int page = 1,
        int pageSize = Paging.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var reservations = await repository.ListAllAsync(tenantId, status, cancellationToken);
        var items = reservations.Select(ReservationResponse.From);

        return TypedResults.Ok(Paging.From(items, page, pageSize));
    }

    private static async Task<Ok<ReservationResponse>> Get(
        Guid reservationId,
        IReservationRepository repository,
        CancellationToken cancellationToken) =>
        TypedResults.Ok(ReservationResponse.From(
            await repository.GetByIdAsync(new ReservationId(reservationId), cancellationToken)));

    private static async Task<Ok<ReservationResponse>> Confirm(
        Guid reservationId,
        ConfirmReservationRequest request,
        IReservationRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var reservation = await repository.GetByIdAsync(new ReservationId(reservationId), cancellationToken);
        reservation.MarkConfirmed(request.ProviderReference, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(ReservationResponse.From(reservation));
    }

    private static async Task<Ok<ReservationResponse>> Cancel(
        Guid reservationId,
        ReservationReasonRequest request,
        IReservationRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var reservation = await repository.GetByIdAsync(new ReservationId(reservationId), cancellationToken);
        reservation.Cancel(request.Reason, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(ReservationResponse.From(reservation));
    }

    private static async Task<Ok<ReservationResponse>> Fail(
        Guid reservationId,
        ReservationReasonRequest request,
        IReservationRepository repository,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var reservation = await repository.GetByIdAsync(new ReservationId(reservationId), cancellationToken);
        reservation.MarkFailed(request.Reason, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return TypedResults.Ok(ReservationResponse.From(reservation));
    }
}
