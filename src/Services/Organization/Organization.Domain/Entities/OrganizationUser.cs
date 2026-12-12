using BuildingBlocks.Domain.Primitives;
using TravelHub.Organization.Domain.Ids;

namespace TravelHub.Organization.Domain.Entities;

/// <summary>
/// A user of a tenant. It lives inside the Tenant aggregate: nothing changes a user
/// without loading the Tenant first.
/// </summary>
public sealed class OrganizationUser : Entity<OrganizationUserId>
{
    // Required by EF Core materialization.
    private OrganizationUser()
    {
    }

    internal OrganizationUser(OrganizationUserId id, string email, string displayName)
        : base(id)
    {
        Email = email;
        DisplayName = displayName;
        IsActive = true;
    }

    public string Email { get; private set; } = string.Empty;

    public string DisplayName { get; private set; } = string.Empty;

    public bool IsActive { get; private set; }

    internal void Deactivate() => IsActive = false;
}
