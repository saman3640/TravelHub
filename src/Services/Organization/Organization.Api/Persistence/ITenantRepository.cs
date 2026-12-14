using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Ids;

namespace Organization.Api.Persistence;

/// <summary>
/// Storage boundary of the service. Phase 2 uses memory; Phase 3 replaces the
/// implementation with EF Core without touching the endpoints.
/// </summary>
public interface ITenantRepository
{
    void Add(Tenant tenant);

    /// <summary>Throws <c>tenant.not_found</c> when the tenant does not exist.</summary>
    Tenant GetById(TenantId id);

    IReadOnlyList<Tenant> ListAll(TenantStatusFilter filter);

    int CountActive(GsaId gsaId);
}

public sealed record TenantStatusFilter(Guid? GsaId, string? Status);
