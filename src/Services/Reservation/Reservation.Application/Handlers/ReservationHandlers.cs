using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using BuildingBlocks.Domain.ValueObjects;
using Reservation.Application.Abstractions;
using Reservation.Application.Commands;
using Reservation.Application.Queries;
using Reservation.Application.Views;
using ReservationAggregate = TravelHub.Reservation.Domain.Aggregates.Reservation;
using TravelHub.Reservation.Domain.Entities;
using TravelHub.Reservation.Domain.Ids;
using TravelHub.Reservation.Domain.ValueObjects;

namespace Reservation.Application.Handlers;

public sealed class CreateReservationHandler(IReservationRepository repository, TimeProvider clock)
    : IRequestHandler<CreateReservationCommand, ReservationView>
{
    public async Task<ReservationView> HandleAsync(CreateReservationCommand request, CancellationToken cancellationToken)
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

        return ReservationView.From(reservation);
    }
}

public sealed class ConfirmReservationHandler(IReservationRepository repository, TimeProvider clock)
    : IRequestHandler<ConfirmReservationCommand, ReservationView>
{
    public async Task<ReservationView> HandleAsync(ConfirmReservationCommand request, CancellationToken cancellationToken)
    {
        var reservation = await repository.GetByIdAsync(
            new ReservationId(request.ReservationId),
            cancellationToken);

        reservation.MarkConfirmed(request.ProviderReference, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return ReservationView.From(reservation);
    }
}

public sealed class CancelReservationHandler(IReservationRepository repository, TimeProvider clock)
    : IRequestHandler<CancelReservationCommand, ReservationView>
{
    public async Task<ReservationView> HandleAsync(CancelReservationCommand request, CancellationToken cancellationToken)
    {
        var reservation = await repository.GetByIdAsync(
            new ReservationId(request.ReservationId),
            cancellationToken);

        reservation.Cancel(request.Reason, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return ReservationView.From(reservation);
    }
}

public sealed class FailReservationHandler(IReservationRepository repository, TimeProvider clock)
    : IRequestHandler<FailReservationCommand, ReservationView>
{
    public async Task<ReservationView> HandleAsync(FailReservationCommand request, CancellationToken cancellationToken)
    {
        var reservation = await repository.GetByIdAsync(
            new ReservationId(request.ReservationId),
            cancellationToken);

        reservation.MarkFailed(request.Reason, clock);
        await repository.SaveChangesAsync(cancellationToken);

        return ReservationView.From(reservation);
    }
}

public sealed class GetReservationHandler(IReservationRepository repository)
    : IRequestHandler<GetReservationQuery, ReservationView>
{
    public async Task<ReservationView> HandleAsync(GetReservationQuery request, CancellationToken cancellationToken) =>
        ReservationView.From(await repository.GetByIdAsync(
            new ReservationId(request.ReservationId),
            cancellationToken));
}

public sealed class ListReservationsHandler(IReservationRepository repository)
    : IRequestHandler<ListReservationsQuery, PagedResult<ReservationView>>
{
    public async Task<PagedResult<ReservationView>> HandleAsync(
        ListReservationsQuery request,
        CancellationToken cancellationToken)
    {
        var reservations = await repository.ListAllAsync(request.TenantId, request.Status, cancellationToken);

        return Paging.From(reservations.Select(ReservationView.From), request.Page, request.PageSize);
    }
}
