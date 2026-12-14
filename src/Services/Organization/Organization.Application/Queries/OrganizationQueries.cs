using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using Organization.Application.Views;

namespace Organization.Application.Queries;

public sealed record GetGsaQuery(Guid GsaId) : IQuery<GsaView>;

public sealed record ListGsasQuery(int Page = 1, int PageSize = Paging.DefaultPageSize) : IQuery<PagedResult<GsaView>>;

public sealed record GetTenantQuery(Guid TenantId) : IQuery<TenantView>;

public sealed record ListTenantsQuery(
    Guid? GsaId = null,
    string? Status = null,
    int Page = 1,
    int PageSize = Paging.DefaultPageSize) : IQuery<PagedResult<TenantView>>;
