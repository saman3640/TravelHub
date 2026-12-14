using BuildingBlocks.Application.Messaging;
using Organization.Application.Views;

namespace Organization.Application.Commands;

// A command carries exactly the data the use case needs. It is a record, so it is
// immutable and easy to compare in a test.

public sealed record CreateGsaCommand(string Name, string Code) : ICommand<GsaView>;

public sealed record DeactivateGsaCommand(Guid GsaId) : ICommand<GsaView>;

public sealed record CreateTenantCommand(
    Guid GsaId,
    string Code,
    string Name,
    string Email,
    string Phone,
    string Address) : ICommand<TenantView>;

public sealed record ActivateTenantCommand(Guid TenantId) : ICommand<TenantView>;

public sealed record SuspendTenantCommand(Guid TenantId, string Reason) : ICommand<TenantView>;

public sealed record ReactivateTenantCommand(Guid TenantId) : ICommand<TenantView>;

public sealed record AddTenantUserCommand(Guid TenantId, string Email, string DisplayName) : ICommand<OrganizationUserView>;
