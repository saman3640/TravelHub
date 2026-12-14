using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Ids;

namespace Organization.Application.Abstractions;

/// <summary>
/// The use case says what it needs; Infrastructure decides how. The interface lives in
/// Application, so Application never references EF Core.
/// </summary>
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
