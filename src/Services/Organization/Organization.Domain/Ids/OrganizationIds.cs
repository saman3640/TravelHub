namespace TravelHub.Organization.Domain.Ids;

/// <summary>Strongly typed id. A GsaId cannot be passed where a TenantId is expected.</summary>
public readonly record struct GsaId(Guid Value)
{
    public static GsaId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}

public readonly record struct TenantId(Guid Value)
{
    public static TenantId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}

public readonly record struct OrganizationUserId(Guid Value)
{
    public static OrganizationUserId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
