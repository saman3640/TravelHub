namespace TravelHub.Organization.Domain.Enums;

/// <summary>
/// Lifecycle of a tenant. Movement is one way only:
/// Pending -> Active -> Suspended -> Closed.
/// </summary>
public enum TenantStatus
{
    Pending = 0,
    Active = 1,
    Suspended = 2,
    Closed = 3,
}
