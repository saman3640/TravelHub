using System.Net;
using System.Net.Http.Json;
using BuildingBlocks.Security;
using Microsoft.AspNetCore.Mvc.Testing;
using Reservation.Api;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// The security tests. Each one names the attacker: anonymous, under-privileged, or a
/// user of another tenant who changes the id in the URL (IDOR).
/// </summary>
[Collection(PostgresTestGroup.Name)]
public sealed class ReservationAuthorizationTests : ApiTestBase, IDisposable
{
    private readonly ReservationApiFactory _factory;

    public ReservationAuthorizationTests(PostgresFixture postgres) =>
        _factory = new ReservationApiFactory(postgres.ConnectionString);

    public void Dispose() => _factory.Dispose();

    private HttpClient Client => _factory.CreateClient();

    [PostgresFact]
    public async Task Given_no_token_When_a_reservation_is_requested_Then_it_returns_401()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/reservations");
        request.Headers.Add("X-Test-Anonymous", "true");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task Given_read_only_permission_When_a_reservation_is_created_Then_it_returns_403()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/reservations")
        {
            Content = Json(ReservationBody(Guid.NewGuid(), "RES-2001")),
        };
        request.WithIdentity(Guid.NewGuid(), Permissions.ReservationRead);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Given_a_reservation_of_tenant_A_When_tenant_B_reads_it_Then_it_returns_404()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var reservationId = await CreateAsPlatform(tenantA, "RES-2002");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/reservations/{reservationId}");
        request.WithIdentity(tenantB, Permissions.ReservationRead);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("reservation.not_found", body.GetProperty("code").GetString());
    }

    [PostgresFact]
    public async Task Given_a_tenant_user_When_it_reads_its_own_reservation_Then_it_returns_200()
    {
        var tenantA = Guid.NewGuid();
        var reservationId = await CreateAsPlatform(tenantA, "RES-2003");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/reservations/{reservationId}");
        request.WithIdentity(tenantA, Permissions.ReservationRead);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal(tenantA, body.GetProperty("tenantId").GetGuid());
    }

    [PostgresFact]
    public async Task Given_a_tenant_user_When_it_asks_for_another_tenant_in_the_list_Then_it_returns_404()
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/reservations?tenantId={Guid.NewGuid()}");
        request.WithIdentity(Guid.NewGuid(), Permissions.ReservationRead);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<Guid> CreateAsPlatform(Guid tenantId, string code)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/reservations")
        {
            Content = Json(ReservationBody(tenantId, code)),
        };
        request.WithIdentity(tenantId: null);

        var response = await Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }

    private static object ReservationBody(Guid tenantId, string code) => new
    {
        tenantId,
        code,
        customerEmail = "guest@example.com",
        items = new object[]
        {
            new
            {
                description = "Flight",
                start = "2026-05-01T08:00:00Z",
                end = "2026-05-01T10:00:00Z",
                amount = 99.99m,
                currency = "USD",
            },
        },
    };
}

[Collection(PostgresTestGroup.Name)]
public sealed class OrganizationAuthorizationTests : ApiTestBase, IDisposable
{
    private readonly OrganizationApiFactory _factory;

    public OrganizationAuthorizationTests(PostgresFixture postgres) =>
        _factory = new OrganizationApiFactory(postgres.ConnectionString);

    public void Dispose() => _factory.Dispose();

    private HttpClient Client => _factory.CreateClient();

    [PostgresFact]
    public async Task Given_a_tenant_user_When_it_reads_another_tenant_by_url_Then_it_returns_404()
    {
        var gsaId = await CreateGsa();
        var tenantA = await CreateTenant(gsaId, "AUTH-01");
        var tenantB = await CreateTenant(gsaId, "AUTH-02");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantB}");
        request.WithIdentity(tenantA, Permissions.TenantRead);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Given_a_tenant_user_When_it_reads_its_own_tenant_Then_it_returns_200()
    {
        var gsaId = await CreateGsa();
        var tenantA = await CreateTenant(gsaId, "AUTH-03");

        using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/tenants/{tenantA}");
        request.WithIdentity(tenantA, Permissions.TenantRead);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [PostgresFact]
    public async Task Given_a_tenant_user_When_it_creates_a_gsa_Then_it_returns_403()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/gsas")
        {
            Content = Json(new { name = "Forbidden GSA", code = "AUTH-NO" }),
        };
        request.WithIdentity(Guid.NewGuid(), Permissions.TenantRead);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private async Task<Guid> CreateGsa()
    {
        var code = "AUTH-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var response = await Client.PostAsJsonAsync("/api/gsas", new { name = "GSA " + code, code });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }

    private async Task<Guid> CreateTenant(Guid gsaId, string code)
    {
        var response = await Client.PostAsJsonAsync(
            $"/api/gsas/{gsaId}/tenants",
            new
            {
                code = code + "-" + Guid.NewGuid().ToString("N")[..6],
                name = "Tenant " + code,
                contact = new { email = "ops@example.com", phone = "+989121234567", address = "Tehran" },
            });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }
}
