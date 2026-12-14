using BuildingBlocks.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Enums;
using TravelHub.Organization.Domain.Ids;

namespace Organization.Infrastructure.Persistence;

public interface ITenantRepository
{
    Task AddAsync(Tenant tenant, CancellationToken cancellationToken);

    /// <summary>Throws <c>tenant.not_found</c> when the tenant does not exist.</summary>
    Task<Tenant> GetByIdAsync(TenantId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Tenant>> ListAllAsync(TenantStatusFilter filter, CancellationToken cancellationToken);

    Task<int> CountActiveAsync(GsaId gsaId, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed record TenantStatusFilter(Guid? GsaId, string? Status);

public interface IGsaRepository
{
    Task AddAsync(Gsa gsa, CancellationToken cancellationToken);

    /// <summary>Throws <c>gsa.not_found</c> when the GSA does not exist.</summary>
    Task<Gsa> GetByIdAsync(GsaId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Gsa>> ListAllAsync(CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public sealed class TenantRepository(OrganizationDbContext context) : ITenantRepository
{
    public async Task AddAsync(Tenant tenant, CancellationToken cancellationToken)
    {
        context.Tenants.Add(tenant);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Tenant> GetByIdAsync(TenantId id, CancellationToken cancellationToken) =>
        await context.Tenants.FirstOrDefaultAsync(tenant => tenant.Id == id, cancellationToken)
        ?? throw DomainException.Create("tenant.not_found", $"Tenant '{id}' does not exist.");

    public async Task<IReadOnlyList<Tenant>> ListAllAsync(TenantStatusFilter filter, CancellationToken cancellationToken)
    {
        var query = context.Tenants.AsNoTracking();

        if (filter.GsaId is not null)
        {
            var gsaId = new GsaId(filter.GsaId.Value);
            query = query.Where(tenant => tenant.GsaId == gsaId);
        }

        if (!string.IsNullOrWhiteSpace(filter.Status)
            && Enum.TryParse<TenantStatus>(filter.Status, ignoreCase: true, out var status))
        {
            query = query.Where(tenant => tenant.Status == status);
        }

        return await query
            .OrderBy(tenant => tenant.Code.Value)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountActiveAsync(GsaId gsaId, CancellationToken cancellationToken) =>
        context.Tenants.CountAsync(
            tenant => tenant.GsaId == gsaId && tenant.Status == TenantStatus.Active,
            cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}

public sealed class GsaRepository(OrganizationDbContext context) : IGsaRepository
{
    public async Task AddAsync(Gsa gsa, CancellationToken cancellationToken)
    {
        context.Gsas.Add(gsa);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<Gsa> GetByIdAsync(GsaId id, CancellationToken cancellationToken) =>
        await context.Gsas.FirstOrDefaultAsync(gsa => gsa.Id == id, cancellationToken)
        ?? throw DomainException.Create("gsa.not_found", $"GSA '{id}' does not exist.");

    public async Task<IReadOnlyList<Gsa>> ListAllAsync(CancellationToken cancellationToken) =>
        await context.Gsas.AsNoTracking().OrderBy(gsa => gsa.Code).ToListAsync(cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);
}
