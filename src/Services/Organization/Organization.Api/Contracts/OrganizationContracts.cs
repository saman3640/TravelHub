using System.ComponentModel.DataAnnotations;
using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Entities;

namespace Organization.Api.Contracts;

// Request and response types are not domain entities. A change in the database shape
// must not break the public API, and a client must not see internal state.

public sealed record CreateGsaRequest(
    [property: Required, StringLength(128)] string Name,
    [property: Required, StringLength(32)] string Code);

public sealed record GsaResponse(Guid Id, string Name, string Code, bool IsActive)
{
    public static GsaResponse From(Gsa gsa) => new(gsa.Id.Value, gsa.Name, gsa.Code, gsa.IsActive);
}

public sealed record ContactRequest(
    [property: Required, StringLength(256)] string Email,
    [property: Required, StringLength(32)] string Phone,
    [property: Required, StringLength(256)] string Address);

public sealed record ContactResponse(string Email, string Phone, string Address);

public sealed record CreateTenantRequest(
    [property: Required, StringLength(20)] string Code,
    [property: Required, StringLength(128)] string Name,
    [property: Required] ContactRequest Contact);

public sealed record AddUserRequest(
    [property: Required, StringLength(256), EmailAddress] string Email,
    [property: Required, StringLength(128)] string DisplayName);

public sealed record SuspendTenantRequest([property: Required, StringLength(512)] string Reason);

public sealed record OrganizationUserResponse(Guid Id, string Email, string DisplayName, bool IsActive)
{
    public static OrganizationUserResponse From(OrganizationUser user) =>
        new(user.Id.Value, user.Email, user.DisplayName, user.IsActive);
}

public sealed record TenantResponse(
    Guid Id,
    Guid GsaId,
    string Code,
    string Name,
    string Status,
    ContactResponse Contact,
    IReadOnlyList<OrganizationUserResponse> Users)
{
    public static TenantResponse From(Tenant tenant) => new(
        tenant.Id.Value,
        tenant.GsaId.Value,
        tenant.Code.Value,
        tenant.Name,
        tenant.Status.ToString(),
        new ContactResponse(tenant.ContactInfo.Email, tenant.ContactInfo.Phone, tenant.ContactInfo.Address),
        tenant.Users.Select(OrganizationUserResponse.From).ToList());
}
