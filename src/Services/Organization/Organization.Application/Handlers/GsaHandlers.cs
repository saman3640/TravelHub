using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Application.Paging;
using Organization.Application.Abstractions;
using Organization.Application.Commands;
using Organization.Application.Queries;
using Organization.Application.Views;
using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Ids;

namespace Organization.Application.Handlers;

public sealed class CreateGsaHandler(IGsaRepository repository) : IRequestHandler<CreateGsaCommand, GsaView>
{
    public async Task<GsaView> HandleAsync(CreateGsaCommand request, CancellationToken cancellationToken)
    {
        var gsa = Gsa.Create(request.Name, request.Code);
        await repository.AddAsync(gsa, cancellationToken);

        return GsaView.From(gsa);
    }
}

public sealed class DeactivateGsaHandler(IGsaRepository gsas, ITenantRepository tenants)
    : IRequestHandler<DeactivateGsaCommand, GsaView>
{
    public async Task<GsaView> HandleAsync(DeactivateGsaCommand request, CancellationToken cancellationToken)
    {
        var gsa = await gsas.GetByIdAsync(new GsaId(request.GsaId), cancellationToken);

        // A different aggregate owns the count; the use case supplies it.
        var activeTenants = await tenants.CountActiveAsync(gsa.Id, cancellationToken);

        gsa.Deactivate(activeTenants);
        await gsas.SaveChangesAsync(cancellationToken);

        return GsaView.From(gsa);
    }
}

public sealed class GetGsaHandler(IGsaRepository repository) : IRequestHandler<GetGsaQuery, GsaView>
{
    public async Task<GsaView> HandleAsync(GetGsaQuery request, CancellationToken cancellationToken) =>
        GsaView.From(await repository.GetByIdAsync(new GsaId(request.GsaId), cancellationToken));
}

public sealed class ListGsasHandler(IGsaRepository repository)
    : IRequestHandler<ListGsasQuery, PagedResult<GsaView>>
{
    public async Task<PagedResult<GsaView>> HandleAsync(ListGsasQuery request, CancellationToken cancellationToken)
    {
        var gsas = await repository.ListAllAsync(cancellationToken);

        return Paging.From(gsas.Select(GsaView.From), request.Page, request.PageSize);
    }
}
