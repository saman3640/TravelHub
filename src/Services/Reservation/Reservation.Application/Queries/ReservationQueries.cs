using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using BuildingBlocks.Contracts;
using Reservation.Application.Views;

namespace Reservation.Application.Queries;

public sealed record GetReservationQuery(
    Guid ReservationId,
    Guid? TenantId = null) : IQuery<ReservationView>;

public sealed record SearchReservationsQuery(
    Guid? TenantId = null,
    string? Query = null) : IQuery<IReadOnlyList<ReservationSearchDocument>>;

public sealed record ListReservationsQuery(
    Guid? TenantId = null,
    string? Status = null,
    int Page = 1,
    int PageSize = Paging.DefaultPageSize) : IQuery<PagedResult<ReservationView>>;
