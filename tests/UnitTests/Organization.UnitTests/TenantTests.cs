using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Testing;
using TravelHub.Organization.Domain.Aggregates;
using TravelHub.Organization.Domain.Enums;
using TravelHub.Organization.Domain.Events;
using TravelHub.Organization.Domain.Ids;
using TravelHub.Organization.Domain.ValueObjects;

namespace Organization.UnitTests;

public class TenantTests
{
    private static readonly TimeProvider Clock = new TestTimeProvider();

    private static ContactInfo Contact() =>
        ContactInfo.Create("agency@example.com", "+989121234567", "Tehran, Vali-Asr 1");

    private static Tenant NewTenant() => Tenant.Create(
        GsaId.New(),
        TenantCode.Create("TEHRAN-01"),
        "Tehran Travel",
        Contact(),
        Clock);

    [Fact]
    public void A_new_tenant_starts_pending_and_raises_created()
    {
        var tenant = NewTenant();

        Assert.Equal(TenantStatus.Pending, tenant.Status);
        var created = Assert.IsType<TenantCreated>(Assert.Single(tenant.DomainEvents));
        Assert.Equal("TEHRAN-01", created.Code);
    }

    [Fact]
    public void Pending_tenant_can_be_activated()
    {
        var tenant = NewTenant();
        tenant.ClearDomainEvents();

        tenant.Activate(Clock);

        Assert.Equal(TenantStatus.Active, tenant.Status);
        Assert.IsType<TenantActivated>(Assert.Single(tenant.DomainEvents));
    }

    [Fact]
    public void Pending_tenant_cannot_be_suspended()
    {
        var tenant = NewTenant();

        var error = Assert.Throws<DomainException>(() => tenant.Suspend("fraud", Clock));

        Assert.Equal("tenant.invalid_transition", error.Code);
        Assert.Equal(TenantStatus.Pending, tenant.Status);
    }

    [Fact]
    public void Suspending_needs_a_reason()
    {
        var tenant = NewTenant();
        tenant.Activate(Clock);

        var error = Assert.Throws<DomainException>(() => tenant.Suspend("  ", Clock));

        Assert.Equal("tenant.reason_required", error.Code);
        Assert.Equal(TenantStatus.Active, tenant.Status);
    }

    [Fact]
    public void A_closed_tenant_cannot_change_its_contact_info()
    {
        var tenant = NewTenant();
        tenant.Activate(Clock);
        tenant.Close(Clock);

        var error = Assert.Throws<DomainException>(
            () => tenant.ChangeContactInfo(Contact()));

        Assert.Equal("tenant.closed", error.Code);
    }

    [Fact]
    public void The_same_user_email_cannot_be_added_twice_to_a_tenant()
    {
        var tenant = NewTenant();
        tenant.AddUser("Agent@Example.com", "Agent One");

        var error = Assert.Throws<DomainException>(() => tenant.AddUser("agent@example.com", "Agent Two"));

        Assert.Equal("user.email_duplicate", error.Code);
        Assert.Single(tenant.Users);
    }

    [Fact]
    public void A_tenant_code_is_normalized_and_validated()
    {
        Assert.Equal("TEHRAN-01", TenantCode.Create(" tehran-01 ").Value);

        var error = Assert.Throws<DomainException>(() => TenantCode.Create("t"));

        Assert.Equal("tenant_code.invalid", error.Code);
    }
}

public class GsaTests
{
    [Fact]
    public void A_gsa_with_active_tenants_cannot_be_deactivated()
    {
        var gsa = Gsa.Create("Iran GSA", "GSA-IR-01");

        var error = Assert.Throws<DomainException>(() => gsa.Deactivate(activeTenantCount: 2));

        Assert.Equal("gsa.has_active_tenants", error.Code);
        Assert.True(gsa.IsActive);
    }

    [Fact]
    public void A_gsa_without_active_tenants_can_be_deactivated_once()
    {
        var gsa = Gsa.Create("Iran GSA", "GSA-IR-01");

        gsa.Deactivate(activeTenantCount: 0);
        Assert.False(gsa.IsActive);

        var error = Assert.Throws<DomainException>(() => gsa.Deactivate(activeTenantCount: 0));
        Assert.Equal("gsa.already_inactive", error.Code);
    }
}
