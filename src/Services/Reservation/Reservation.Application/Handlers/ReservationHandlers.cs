using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using BuildingBlocks.Contracts;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Observability;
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

public sealed class CreateReservationHandler(
    IReservationRepository repository,
    IReservationSearchIndex search,
    TimeProvider clock)
    : IRequestHandler<CreateReservationCommand, ReservationView>
{
    public async Task<ReservationView> HandleAsync(CreateReservationCommand request, CancellationToken cancellationToken)
    {
        using var activity = TravelHubDiagnostics.ActivitySource.StartActivity("reservation.create");
        activity?.SetTag("tenant.id", request.TenantId);
        activity?.SetTag("reservation.code", request.Code);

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
        await search.IndexAsync(reservation.ToSearchDocument(), cancellationToken);
        TravelHubMetrics.ReservationsCreated.Add(1, new KeyValuePair<string, object?>("tenant.id", reservation.TenantId));

        return ReservationView.From(reservation);
    }
}

public sealed class ConfirmReservationHandler(
    IReservationRepository repository,
    IReservationNotifier notifier,
    IReservationSearchIndex search,
    TimeProvider clock) : IRequestHandler<ConfirmReservationCommand, ReservationView>
{
    public async Task<ReservationView> HandleAsync(ConfirmReservationCommand request, CancellationToken cancellationToken)
    {
        var reservation = await repository.GetByIdAsync(
            new ReservationId(request.ReservationId),
            cancellationToken);

        reservation.EnsureTenant(request.TenantId);
        reservation.MarkConfirmed(request.ProviderReference, clock);
        await repository.SaveChangesAsync(cancellationToken);
        TravelHubMetrics.ReservationStatusChanges.Add(1, new KeyValuePair<string, object?>("status", reservation.Status.ToString()));

        var view = ReservationView.From(reservation);
        await search.IndexAsync(reservation.ToSearchDocument(), cancellationToken);
        await notifier.StatusChangedAsync(reservation.TenantId, view, cancellationToken);

        return view;
    }
}

public sealed class CancelReservationHandler(
    IReservationRepository repository,
    IReservationNotifier notifier,
    IReservationSearchIndex search,
    TimeProvider clock) : IRequestHandler<CancelReservationCommand, ReservationView>
{
    public async Task<ReservationView> HandleAsync(CancelReservationCommand request, CancellationToken cancellationToken)
    {
        var reservation = await repository.GetByIdAsync(
            new ReservationId(request.ReservationId),
            cancellationToken);

        reservation.EnsureTenant(request.TenantId);
        reservation.Cancel(request.Reason, clock);
        await repository.SaveChangesAsync(cancellationToken);
        TravelHubMetrics.ReservationStatusChanges.Add(1, new KeyValuePair<string, object?>("status", reservation.Status.ToString()));

        var view = ReservationView.From(reservation);
        await search.IndexAsync(reservation.ToSearchDocument(), cancellationToken);
        await notifier.StatusChangedAsync(reservation.TenantId, view, cancellationToken);

        return view;
    }
}

public sealed class FailReservationHandler(
    IReservationRepository repository,
    IReservationNotifier notifier,
    IReservationSearchIndex search,
    TimeProvider clock) : IRequestHandler<FailReservationCommand, ReservationView>
{
    public async Task<ReservationView> HandleAsync(FailReservationCommand request, CancellationToken cancellationToken)
    {
        var reservation = await repository.GetByIdAsync(
            new ReservationId(request.ReservationId),
            cancellationToken);

        reservation.EnsureTenant(request.TenantId);
        reservation.MarkFailed(request.Reason, clock);
        await repository.SaveChangesAsync(cancellationToken);
        TravelHubMetrics.ReservationStatusChanges.Add(1, new KeyValuePair<string, object?>("status", reservation.Status.ToString()));

        var view = ReservationView.From(reservation);
        await search.IndexAsync(reservation.ToSearchDocument(), cancellationToken);
        await notifier.StatusChangedAsync(reservation.TenantId, view, cancellationToken);

        return view;
    }
}

public sealed class SearchReservationsHandler(IReservationSearchIndex search)
    : IRequestHandler<SearchReservationsQuery, IReadOnlyList<ReservationSearchDocument>>
{
    public Task<IReadOnlyList<ReservationSearchDocument>> HandleAsync(
        SearchReservationsQuery request,
        CancellationToken cancellationToken) =>
        search.SearchAsync(request.TenantId, request.Query, cancellationToken);
}

public sealed class GetReservationHandler(IReservationRepository repository)
    : IRequestHandler<GetReservationQuery, ReservationView>
{
    public async Task<ReservationView> HandleAsync(GetReservationQuery request, CancellationToken cancellationToken)
    {
        var reservation = await repository.GetByIdAsync(
            new ReservationId(request.ReservationId),
            cancellationToken);

        return ReservationView.From(reservation.EnsureTenant(request.TenantId));
    }
}

public sealed class ListReservationsHandler(IReservationRepository repository)
    : IRequestHandler<ListReservationsQuery, PagedResult<ReservationView>>
{
    public async Task<PagedResult<ReservationView>> HandleAsync(
        ListReservationsQuery request,
        CancellationToken cancellationToken)
    {
        var reservations = await repository.ListAllAsync(request.TenantId, request.Status, cancellationToken);

        // The repository filter is not a security boundary on its own; keep the
        // tenant condition here as the second line of defence.
        return Paging.From(
            reservations
                .Where(reservation => request.TenantId is null || reservation.TenantId == request.TenantId)
                .Select(ReservationView.From),
            request.Page,
            request.PageSize);
    }
}

public static class ReservationSearchMapper
{
    public static ReservationSearchDocument ToSearchDocument(this ReservationAggregate reservation) => new(
        reservation.Id.Value,
        reservation.TenantId,
        reservation.Code,
        reservation.CustomerEmail,
        reservation.Status.ToString(),
        reservation.TotalPrice.Amount,
        reservation.TotalPrice.Currency.Code);
}

internal static class ReservationTenantGuard
{
    /// <summary>
    /// A caller outside the tenant sees the same answer as an unknown id: 404.
    /// The check runs before any state change.
    /// </summary>
    public static ReservationAggregate EnsureTenant(this ReservationAggregate reservation, Guid? tenantId)
    {
        if (tenantId is { } scope && reservation.TenantId != scope)
        {
            throw DomainException.Create("reservation.not_found", "The reservation was not found.");
        }

        return reservation;
    }
}
