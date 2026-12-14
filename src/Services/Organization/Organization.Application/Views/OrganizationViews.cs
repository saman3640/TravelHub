using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Entities;

namespace Organization.Application.Views;

// Read models of the use cases. The API serializes them; they carry no behaviour
// and no EF Core type, so a change in storage cannot leak to the client.

public sealed record GsaView(Guid Id, string Name, string Code, bool IsActive)
{
    public static GsaView From(Gsa gsa) => new(gsa.Id.Value, gsa.Name, gsa.Code, gsa.IsActive);
}

public sealed record OrganizationUserView(Guid Id, string Email, string DisplayName, bool IsActive)
{
    public static OrganizationUserView From(OrganizationUser user) =>
        new(user.Id.Value, user.Email, user.DisplayName, user.IsActive);
}

public sealed record TenantView(
    Guid Id,
    Guid GsaId,
    string Code,
    string Name,
    string Status,
    string Email,
    string Phone,
    string Address,
    IReadOnlyList<OrganizationUserView> Users)
{
    public static TenantView From(Tenant tenant) => new(
        tenant.Id.Value,
        tenant.GsaId.Value,
        tenant.Code.Value,
        tenant.Name,
        tenant.Status.ToString(),
        tenant.ContactInfo.Email,
        tenant.ContactInfo.Phone,
        tenant.ContactInfo.Address,
        tenant.Users.Select(OrganizationUserView.From).ToList());
}
