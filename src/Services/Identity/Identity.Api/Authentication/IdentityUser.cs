namespace Identity.Api.Authentication;

/// <summary>One account. The password hash never leaves this service.</summary>
public sealed record IdentityUser(
    Guid Id,
    string Email,
    string DisplayName,
    string PasswordHash,
    Guid? TenantId,
    Guid? GsaId,
    string Scope,
    IReadOnlyList<string> Permissions)
{
    public bool IsActive { get; init; } = true;
}

/// <summary>Service-to-service client. It has permissions but no tenant.</summary>
public sealed record ServiceClient(
    string ClientId,
    string Secret,
    string Scope,
    IReadOnlyList<string> Permissions);

public interface IUserDirectory
{
    IdentityUser? FindByEmail(string email);

    IdentityUser? FindById(Guid id);

    ServiceClient? FindClient(string clientId);
}
