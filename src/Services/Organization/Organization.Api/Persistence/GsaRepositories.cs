using BuildingBlocks.Domain.Exceptions;
using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Enums;
using TravelHub.Organization.Domain.Ids;

namespace Organization.Api.Persistence;

public interface IGsaRepository
{
    void Add(Gsa gsa);

    /// <summary>Throws <c>gsa.not_found</c> when the GSA does not exist.</summary>
    Gsa GetById(GsaId id);

    IReadOnlyList<Gsa> ListAll();
}

public sealed class InMemoryTenantRepository : ITenantRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<TenantId, Tenant> _tenants = [];

    public void Add(Tenant tenant)
    {
        lock (_gate)
        {
            _tenants.Add(tenant.Id, tenant);
        }
    }

    public Tenant GetById(TenantId id)
    {
        lock (_gate)
        {
            return _tenants.TryGetValue(id, out var tenant)
                ? tenant
                : throw DomainException.Create("tenant.not_found", $"Tenant '{id}' does not exist.");
        }
    }

    public IReadOnlyList<Tenant> ListAll(TenantStatusFilter filter)
    {
        lock (_gate)
        {
            return _tenants.Values
                .Where(tenant => filter.GsaId is null || tenant.GsaId.Value == filter.GsaId)
                .Where(tenant => string.IsNullOrWhiteSpace(filter.Status)
                    || string.Equals(tenant.Status.ToString(), filter.Status, StringComparison.OrdinalIgnoreCase))
                .OrderBy(tenant => tenant.Code.Value, StringComparer.Ordinal)
                .ToList();
        }
    }

    public int CountActive(GsaId gsaId)
    {
        lock (_gate)
        {
            return _tenants.Values.Count(tenant => tenant.GsaId == gsaId && tenant.Status == TenantStatus.Active);
        }
    }
}

public sealed class InMemoryGsaRepository : IGsaRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<GsaId, Gsa> _gsas = [];

    public void Add(Gsa gsa)
    {
        lock (_gate)
        {
            _gsas.Add(gsa.Id, gsa);
        }
    }

    public Gsa GetById(GsaId id)
    {
        lock (_gate)
        {
            return _gsas.TryGetValue(id, out var gsa)
                ? gsa
                : throw DomainException.Create("gsa.not_found", $"GSA '{id}' does not exist.");
        }
    }

    public IReadOnlyList<Gsa> ListAll()
    {
        lock (_gate)
        {
            return _gsas.Values.OrderBy(gsa => gsa.Code, StringComparer.Ordinal).ToList();
        }
    }
}
