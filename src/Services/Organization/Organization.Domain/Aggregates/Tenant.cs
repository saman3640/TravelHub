using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Domain.Primitives;
using TravelHub.Organization.Domain.Entities;
using TravelHub.Organization.Domain.Enums;
using TravelHub.Organization.Domain.Events;
using TravelHub.Organization.Domain.Ids;
using TravelHub.Organization.Domain.ValueObjects;

namespace TravelHub.Organization.Domain.Aggregates;

/// <summary>
/// A travel agency. The aggregate keeps the status rules and the user list consistent,
/// so no caller can set Status directly.
/// </summary>
public sealed class Tenant : AggregateRoot<TenantId>
{
    private readonly List<OrganizationUser> _users = [];

    private Tenant()
    {
    }

    private Tenant(TenantId id, GsaId gsaId, TenantCode code, string name, ContactInfo contactInfo)
        : base(id)
    {
        GsaId = gsaId;
        Code = code;
        Name = name;
        ContactInfo = contactInfo;
        Status = TenantStatus.Pending;
    }

    public GsaId GsaId { get; private set; }

    public TenantCode Code { get; private set; } = null!;

    public string Name { get; private set; } = string.Empty;

    public ContactInfo ContactInfo { get; private set; } = null!;

    public TenantStatus Status { get; private set; }

    public DateTimeOffset? ClosedOn { get; private set; }

    public IReadOnlyCollection<OrganizationUser> Users => _users.AsReadOnly();

    public static Tenant Create(
        GsaId gsaId,
        TenantCode code,
        string? name,
        ContactInfo contactInfo,
        TimeProvider clock)
    {
        var normalizedName = name?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedName) || normalizedName.Length > 128)
        {
            throw DomainException.Create("tenant.name_required", "A tenant needs a name (max 128 characters).");
        }

        if (contactInfo is null)
        {
            throw DomainException.Create("tenant.contact_required", "A tenant needs contact information.");
        }

        var tenant = new Tenant(TenantId.New(), gsaId, code, normalizedName, contactInfo);
        tenant.RaiseDomainEvent(
            new TenantCreated(tenant.Id, gsaId, code.Value, normalizedName, clock.GetUtcNow()));

        return tenant;
    }

    public void Activate(TimeProvider clock)
    {
        EnsureStatus(TenantStatus.Pending, "activate");

        Status = TenantStatus.Active;
        RaiseDomainEvent(new TenantActivated(Id, clock.GetUtcNow()));
    }

    public void Suspend(string? reason, TimeProvider clock)
    {
        EnsureStatus(TenantStatus.Active, "suspend");

        var normalizedReason = reason?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedReason) || normalizedReason.Length > 512)
        {
            throw DomainException.Create("tenant.reason_required", "A reason is required to suspend a tenant.");
        }

        Status = TenantStatus.Suspended;
        RaiseDomainEvent(new TenantSuspended(Id, normalizedReason, clock.GetUtcNow()));
    }

    /// <summary>A suspended tenant can be switched on again; a closed one cannot.</summary>
    public void Reactivate(TimeProvider clock)
    {
        EnsureStatus(TenantStatus.Suspended, "reactivate");

        Status = TenantStatus.Active;
        RaiseDomainEvent(new TenantActivated(Id, clock.GetUtcNow()));
    }

    public void Close(TimeProvider clock)
    {
        if (Status is not (TenantStatus.Active or TenantStatus.Suspended))
        {
            throw DomainException.Create(
                "tenant.invalid_transition",
                $"A tenant in status {Status} cannot be closed.");
        }

        Status = TenantStatus.Closed;
        ClosedOn = clock.GetUtcNow();
    }

    public void ChangeContactInfo(ContactInfo contactInfo)
    {
        if (Status == TenantStatus.Closed)
        {
            throw DomainException.Create(
                "tenant.closed",
                "The contact information of a closed tenant cannot change.");
        }

        ContactInfo = contactInfo
            ?? throw DomainException.Create("tenant.contact_required", "A tenant needs contact information.");
    }

    public void Rename(string? name)
    {
        if (Status == TenantStatus.Closed)
        {
            throw DomainException.Create("tenant.closed", "A closed tenant cannot be renamed.");
        }

        var normalizedName = name?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedName) || normalizedName.Length > 128)
        {
            throw DomainException.Create("tenant.name_required", "A tenant needs a name (max 128 characters).");
        }

        Name = normalizedName;
    }

    public OrganizationUser AddUser(string? email, string? displayName)
    {
        if (Status == TenantStatus.Closed)
        {
            throw DomainException.Create("tenant.closed", "A closed tenant cannot get new users.");
        }

        var normalizedEmail = email?.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(normalizedEmail)
            || normalizedEmail.Length > 256
            || normalizedEmail.IndexOf('@', StringComparison.Ordinal) <= 0)
        {
            throw DomainException.Create(
                "user.email_invalid",
                $"'{email}' is not a valid e-mail address.");
        }

        if (_users.Any(u => u.Email == normalizedEmail))
        {
            throw DomainException.Create(
                "user.email_duplicate",
                $"The tenant already has a user with e-mail '{normalizedEmail}'.");
        }

        var normalizedDisplayName = displayName?.Trim();

        if (string.IsNullOrWhiteSpace(normalizedDisplayName) || normalizedDisplayName.Length > 128)
        {
            throw DomainException.Create("user.display_name_required", "A user needs a display name.");
        }

        var user = new OrganizationUser(OrganizationUserId.New(), normalizedEmail, normalizedDisplayName);
        _users.Add(user);

        return user;
    }

    public void DeactivateUser(OrganizationUserId userId)
    {
        var user = _users.FirstOrDefault(u => u.Id == userId)
            ?? throw DomainException.Create("user.not_found", "The user does not belong to this tenant.");

        user.Deactivate();
    }

    private void EnsureStatus(TenantStatus expected, string operation)
    {
        if (Status != expected)
        {
            throw DomainException.Create(
                "tenant.invalid_transition",
                $"Cannot {operation} a tenant in status {Status}. Expected {expected}.");
        }
    }
}
