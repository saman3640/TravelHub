using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.Primitives;
using TravelHub.Organization.Domain.Ids;

namespace TravelHub.Organization.Domain.Aggregates;

/// <summary>
/// General Sales Agent: the level between the platform and its tenants.
/// </summary>
public sealed class Gsa : AggregateRoot<GsaId>
{
    private Gsa()
    {
    }

    private Gsa(GsaId id, string name, string code)
        : base(id)
    {
        Name = name;
        Code = code;
        IsActive = true;
    }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Short reference used in reports, for example "GSA-IR-01".</summary>
    public string Code { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    public static Gsa Create(string? name, string? code)
    {
        var normalizedName = name?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedName) || normalizedName.Length > 128)
        {
            throw DomainException.Create("gsa.name_required", "A GSA needs a name (max 128 characters).");
        }

        var normalizedCode = code?.Trim().ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(normalizedCode) || normalizedCode.Length > 32)
        {
            throw DomainException.Create("gsa.code_required", "A GSA needs a code (max 32 characters).");
        }

        return new Gsa(GsaId.New(), normalizedName, normalizedCode);
    }

    public void Rename(string? name)
    {
        var normalizedName = name?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedName) || normalizedName.Length > 128)
        {
            throw DomainException.Create("gsa.name_required", "A GSA needs a name (max 128 characters).");
        }

        Name = normalizedName;
    }

    /// <summary>
    /// A GSA with active tenants cannot be deactivated. The caller supplies the count
    /// because tenants are a different aggregate; the check belongs to the use case.
    /// </summary>
    public void Deactivate(int activeTenantCount)
    {
        if (!IsActive)
        {
            throw DomainException.Create("gsa.already_inactive", "This GSA is already inactive.");
        }

        if (activeTenantCount > 0)
        {
            throw DomainException.Create(
                "gsa.has_active_tenants",
                "A GSA with active tenants cannot be deactivated.");
        }

        IsActive = false;
    }
}
