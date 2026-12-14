using Microsoft.Extensions.Options;

namespace Identity.Api.Authentication;

public sealed class IdentityOptions
{
    public const string SectionName = "Identity";

    /// <summary>Development only. Each configured user gets this password at startup.</summary>
    public string DemoPassword { get; set; } = string.Empty;

    public List<DemoUserOptions> Users { get; set; } = [];

    public List<ClientOptions> Clients { get; set; } = [];
}

public sealed class DemoUserOptions
{
    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public Guid? TenantId { get; set; }

    public Guid? GsaId { get; set; }

    public string Scope { get; set; } = "tenant";

    public List<string> Permissions { get; set; } = [];
}

public sealed class ClientOptions
{
    public string ClientId { get; set; } = string.Empty;

    public string Secret { get; set; } = string.Empty;

    public string Scope { get; set; } = "service";

    public List<string> Permissions { get; set; } = [];
}

/// <summary>
/// Reads accounts from configuration. A real product stores them in a database; this
/// service keeps the same tokens and claims, so the storage swap does not touch an API.
/// </summary>
public sealed class ConfigurationUserDirectory : IUserDirectory
{
    private readonly Dictionary<string, IdentityUser> _byEmail = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Guid, IdentityUser> _byId = [];
    private readonly Dictionary<string, ServiceClient> _clients = new(StringComparer.Ordinal);

    public ConfigurationUserDirectory(IOptions<IdentityOptions> options, PasswordHasher passwordHasher)
    {
        var settings = options.Value;

        foreach (var user in settings.Users)
        {
            var id = Guid.NewGuid();
            var account = new IdentityUser(
                id,
                user.Email.Trim().ToLowerInvariant(),
                user.DisplayName,
                passwordHasher.Hash(string.IsNullOrWhiteSpace(settings.DemoPassword)
                    ? Guid.NewGuid().ToString("N")
                    : settings.DemoPassword),
                user.TenantId,
                user.GsaId,
                user.Scope,
                user.Permissions);

            _byEmail[account.Email] = account;
            _byId[id] = account;
        }

        foreach (var client in settings.Clients)
        {
            _clients[client.ClientId] = new ServiceClient(
                client.ClientId,
                client.Secret,
                client.Scope,
                client.Permissions);
        }
    }

    public IdentityUser? FindByEmail(string email) =>
        _byEmail.GetValueOrDefault(email.Trim());

    public IdentityUser? FindById(Guid id) => _byId.GetValueOrDefault(id);

    public ServiceClient? FindClient(string clientId) => _clients.GetValueOrDefault(clientId);
}
