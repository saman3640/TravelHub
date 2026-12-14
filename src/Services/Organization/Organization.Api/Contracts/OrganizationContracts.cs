using System.ComponentModel.DataAnnotations;
using Organization.Application.Commands;
using Organization.Application.Queries;

namespace Organization.Api.Contracts;

// HTTP input shape only. The API turns each request into one command or query;
// responses come from Application views, so there is one contract, not two.

public sealed record CreateGsaRequest(
    [property: Required, StringLength(128)] string Name,
    [property: Required, StringLength(32)] string Code)
{
    public CreateGsaCommand ToCommand() => new(Name, Code);
}

public sealed record ContactRequest(
    [property: Required, StringLength(256)] string Email,
    [property: Required, StringLength(32)] string Phone,
    [property: Required, StringLength(256)] string Address);

public sealed record CreateTenantRequest(
    [property: Required, StringLength(20)] string Code,
    [property: Required, StringLength(128)] string Name,
    [property: Required] ContactRequest Contact)
{
    public CreateTenantCommand ToCommand(Guid gsaId) =>
        new(gsaId, Code, Name, Contact.Email, Contact.Phone, Contact.Address);
}

public sealed record AddUserRequest(
    [property: Required, StringLength(256), EmailAddress] string Email,
    [property: Required, StringLength(128)] string DisplayName)
{
    public AddTenantUserCommand ToCommand(Guid tenantId) => new(tenantId, Email, DisplayName);
}

public sealed record SuspendTenantRequest([property: Required, StringLength(512)] string Reason)
{
    public SuspendTenantCommand ToCommand(Guid tenantId) => new(tenantId, Reason);
}
