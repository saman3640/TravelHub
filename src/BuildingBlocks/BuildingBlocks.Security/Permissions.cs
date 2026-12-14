namespace BuildingBlocks.Security;

/// <summary>
/// A permission is a dot-separated name: level.action. The policy name is the same
/// string, so a route, a token claim and a test all speak the same language.
/// Permissions go down the hierarchy Platform → GSA → Tenant.
/// </summary>
public static class Permissions
{
    public const string PlatformManageGsas = "platform.manage_gsas";

    public const string GsaManageTenants = "gsa.manage_tenants";

    public const string TenantRead = "tenant.read";

    public const string TenantManageUsers = "tenant.manage_users";

    public const string ReservationRead = "reservation.read";

    public const string ReservationCreate = "reservation.create";

    public const string WalletRead = "wallet.read";

    public const string WalletOperate = "wallet.operate";

    public const string PaymentRead = "payment.read";

    public const string PaymentCreate = "payment.create";

    /// <summary>Used by tests and by the demo administrator only.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        PlatformManageGsas,
        GsaManageTenants,
        TenantRead,
        TenantManageUsers,
        ReservationRead,
        ReservationCreate,
        WalletRead,
        WalletOperate,
        PaymentRead,
        PaymentCreate,
    ];
}
