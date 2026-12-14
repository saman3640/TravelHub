using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using Organization.Application.Abstractions;
using Organization.Application.Commands;
using Organization.Application.Queries;
using Organization.Application.Views;
using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Ids;
using TravelHub.Organization.Domain.ValueObjects;

namespace Organization.Application.Handlers;

public sealed class CreateTenantHandler(
    IGsaRepository gsas,
    ITenantRepository tenants,
    TimeProvider clock) : IRequestHandler<CreateTenantCommand, TenantView>
{
    public async Task<TenantView> HandleAsync(CreateTenantCommand request, CancellationToken cancellationToken)
    {
        var gsa = await gsas.GetByIdAsync(new GsaId(request.GsaId), cancellationToken);

        var tenant = Tenant.Create(
            gsa.Id,
            TenantCode.Create(request.Code),
            request.Name,
            ContactInfo.Create(request.Email, request.Phone, request.Address),
            clock);

        await tenants.AddAsync(tenant, cancellationToken);

        return TenantView.From(tenant);
    }
}

public sealed class ActivateTenantHandler(ITenantRepository repository, TimeProvider clock)
    : IRequestHandler<ActivateTenantCommand, TenantView>
{
    public async Task<TenantView> HandleAsync(ActivateTenantCommand request, CancellationToken cancellationToken)
    {
        var tenant = await repository.GetByIdAsync(new TenantId(request.TenantId), cancellationToken);
        tenant.Activate(clock);

        await repository.SaveChangesAsync(cancellationToken);

        return TenantView.From(tenant);
    }
}

public sealed class SuspendTenantHandler(ITenantRepository repository, TimeProvider clock)
    : IRequestHandler<SuspendTenantCommand, TenantView>
{
    public async Task<TenantView> HandleAsync(SuspendTenantCommand request, CancellationToken cancellationToken)
    {
        var tenant = await repository.GetByIdAsync(new TenantId(request.TenantId), cancellationToken);
        tenant.Suspend(request.Reason, clock);

        await repository.SaveChangesAsync(cancellationToken);

        return TenantView.From(tenant);
    }
}

public sealed class ReactivateTenantHandler(ITenantRepository repository, TimeProvider clock)
    : IRequestHandler<ReactivateTenantCommand, TenantView>
{
    public async Task<TenantView> HandleAsync(ReactivateTenantCommand request, CancellationToken cancellationToken)
    {
        var tenant = await repository.GetByIdAsync(new TenantId(request.TenantId), cancellationToken);
        tenant.Reactivate(clock);

        await repository.SaveChangesAsync(cancellationToken);

        return TenantView.From(tenant);
    }
}

public sealed class AddTenantUserHandler(ITenantRepository repository)
    : IRequestHandler<AddTenantUserCommand, OrganizationUserView>
{
    public async Task<OrganizationUserView> HandleAsync(AddTenantUserCommand request, CancellationToken cancellationToken)
    {
        var tenant = await repository.GetByIdAsync(new TenantId(request.TenantId), cancellationToken);
        var user = tenant.AddUser(request.Email, request.DisplayName);

        await repository.SaveChangesAsync(cancellationToken);

        return OrganizationUserView.From(user);
    }
}

public sealed class GetTenantHandler(ITenantRepository repository) : IRequestHandler<GetTenantQuery, TenantView>
{
    public async Task<TenantView> HandleAsync(GetTenantQuery request, CancellationToken cancellationToken) =>
        TenantView.From(await repository.GetByIdAsync(new TenantId(request.TenantId), cancellationToken));
}

public sealed class ListTenantsHandler(ITenantRepository repository)
    : IRequestHandler<ListTenantsQuery, PagedResult<TenantView>>
{
    public async Task<PagedResult<TenantView>> HandleAsync(ListTenantsQuery request, CancellationToken cancellationToken)
    {
        var tenants = await repository.ListAllAsync(
            new TenantStatusFilter(request.GsaId, request.Status),
            cancellationToken);

        return Paging.From(tenants.Select(TenantView.From), request.Page, request.PageSize);
    }
}
