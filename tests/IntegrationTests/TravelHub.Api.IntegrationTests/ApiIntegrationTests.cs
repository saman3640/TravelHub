using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Organization.Api;
using Reservation.Api;
using Wallet.Api;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// Starts each API in memory with its test server. No port, no database.
/// The factory is shared per test class because the stores hold state.
/// </summary>
public sealed class OrganizationApiFactory : WebApplicationFactory<OrganizationApiEntryPoint>;

public sealed class ReservationApiFactory : WebApplicationFactory<ReservationApiEntryPoint>;

public sealed class WalletApiFactory : WebApplicationFactory<WalletApiEntryPoint>;

public abstract class ApiTestBase
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected static async Task<JsonElement> ReadJson(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    protected static JsonContent Json(object payload) => JsonContent.Create(payload);
}

public sealed class OrganizationApiTests(OrganizationApiFactory factory)
    : ApiTestBase, IClassFixture<OrganizationApiFactory>
{
    private HttpClient Client => factory.CreateClient();

    [Fact]
    public async Task Given_valid_input_When_a_gsa_is_created_Then_it_returns_201_with_a_location()
    {
        var response = await Client.PostAsync(
            "/api/gsas",
            Json(new { name = "Tehran GSA", code = "GSA-IR-01" }));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);

        var body = await ReadJson(response);
        Assert.Equal("GSA-IR-01", body.GetProperty("code").GetString());
        Assert.True(body.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Given_an_empty_name_When_a_gsa_is_created_Then_validation_returns_400_with_a_code()
    {
        var response = await Client.PostAsync(
            "/api/gsas",
            Json(new { name = "", code = "GSA-IR-02" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await ReadJson(response);
        Assert.Equal("validation.failed", body.GetProperty("code").GetString());
        Assert.True(body.GetProperty("errors").TryGetProperty("Name", out _));
    }

    [Fact]
    public async Task Given_a_tenant_in_pending_When_it_is_activated_Then_the_status_is_active()
    {
        var gsaId = await CreateGsa("GSA-IR-10");
        var tenantId = await CreateTenant(gsaId, "TEHRAN-10");

        var response = await Client.PostAsync($"/api/tenants/{tenantId}/activate", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("Active", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Given_an_activated_tenant_When_it_is_activated_again_Then_it_returns_409_with_the_domain_code()
    {
        var gsaId = await CreateGsa("GSA-IR-11");
        var tenantId = await CreateTenant(gsaId, "TEHRAN-11");
        await Client.PostAsync($"/api/tenants/{tenantId}/activate", null);

        var response = await Client.PostAsync($"/api/tenants/{tenantId}/activate", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("tenant.invalid_transition", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Given_an_unknown_tenant_When_it_is_read_Then_it_returns_404_with_the_domain_code()
    {
        var response = await Client.GetAsync($"/api/tenants/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("tenant.not_found", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Given_a_tenant_with_one_active_tenant_When_the_gsa_is_deactivated_Then_it_returns_400()
    {
        var gsaId = await CreateGsa("GSA-IR-12");
        var tenantId = await CreateTenant(gsaId, "TEHRAN-12");
        await Client.PostAsync($"/api/tenants/{tenantId}/activate", null);

        var response = await Client.PostAsync($"/api/gsas/{gsaId}/deactivate", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("gsa.has_active_tenants", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Given_a_client_correlation_id_When_a_request_is_made_Then_the_same_id_comes_back()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/tenants");
        request.Headers.Add("X-Correlation-Id", "abc-123");

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("abc-123", response.Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task Given_two_tenants_When_they_are_listed_with_paging_Then_the_page_holds_the_expected_metadata()
    {
        var gsaId = await CreateGsa("GSA-IR-13");
        await CreateTenant(gsaId, "TEHRAN-13");
        await CreateTenant(gsaId, "TEHRAN-14");

        var response = await Client.GetAsync($"/api/tenants?gsaId={gsaId}&status=Pending&page=1&pageSize=1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal(2, body.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, body.GetProperty("totalPages").GetInt32());
        Assert.Equal(1, body.GetProperty("items").GetArrayLength());
    }

    private async Task<Guid> CreateGsa(string code)
    {
        var response = await Client.PostAsync("/api/gsas", Json(new { name = "GSA " + code, code }));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }

    private async Task<Guid> CreateTenant(Guid gsaId, string code)
    {
        var response = await Client.PostAsync(
            $"/api/gsas/{gsaId}/tenants",
            Json(new
            {
                code,
                name = "Tenant " + code,
                contact = new { email = "ops@example.com", phone = "+989121234567", address = "Tehran" },
            }));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }
}

public sealed class ReservationApiTests(ReservationApiFactory factory)
    : ApiTestBase, IClassFixture<ReservationApiFactory>
{
    private HttpClient Client => factory.CreateClient();

    [Fact]
    public async Task Given_two_items_When_a_reservation_is_requested_Then_the_domain_sums_the_total()
    {
        var response = await Client.PostAsync("/api/reservations", Json(new
        {
            tenantId = Guid.NewGuid(),
            code = "RES-1001",
            customerEmail = "guest@example.com",
            items = new object[]
            {
                new { description = "Flight THR-IST", start = "2026-03-01T08:00:00Z", end = "2026-03-01T11:00:00Z", amount = 120.5m, currency = "USD" },
                new { description = "Hotel 2 nights", start = "2026-03-01T14:00:00Z", end = "2026-03-03T12:00:00Z", amount = 400m, currency = "USD" },
            },
        }));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        Assert.Equal(520.5m, body.GetProperty("totalAmount").GetDecimal());
        Assert.Equal("USD", body.GetProperty("currency").GetString());
    }

    [Fact]
    public async Task Given_an_item_with_a_bad_date_range_When_the_reservation_is_requested_Then_it_returns_400()
    {
        var response = await Client.PostAsync("/api/reservations", Json(new
        {
            tenantId = Guid.NewGuid(),
            code = "RES-1002",
            customerEmail = "guest@example.com",
            items = new object[]
            {
                new { description = "Flight", start = "2026-03-02T08:00:00Z", end = "2026-03-01T08:00:00Z", amount = 10m, currency = "USD" },
            },
        }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("date_range.invalid", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Given_a_pending_reservation_When_it_is_cancelled_Then_it_returns_200_and_a_reason()
    {
        var reservationId = await CreateReservation("RES-1003");

        var response = await Client.PostAsync(
            $"/api/reservations/{reservationId}/cancel",
            Json(new { reason = "Customer changed plans" }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("Cancelled", body.GetProperty("status").GetString());
        Assert.Equal("Customer changed plans", body.GetProperty("failureReason").GetString());
    }

    [Fact]
    public async Task Given_a_cancelled_reservation_When_it_is_confirmed_Then_it_returns_409()
    {
        var reservationId = await CreateReservation("RES-1004");
        await Client.PostAsync($"/api/reservations/{reservationId}/cancel", Json(new { reason = "Test" }));

        var response = await Client.PostAsync(
            $"/api/reservations/{reservationId}/confirm",
            Json(new { providerReference = "PROV-1" }));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("reservation.invalid_transition", body.GetProperty("code").GetString());
    }

    private async Task<Guid> CreateReservation(string code)
    {
        var response = await Client.PostAsync("/api/reservations", Json(new
        {
            tenantId = Guid.NewGuid(),
            code,
            customerEmail = "guest@example.com",
            items = new object[]
            {
                new { description = "Flight", start = "2026-03-01T08:00:00Z", end = "2026-03-01T10:00:00Z", amount = 99.99m, currency = "USD" },
            },
        }));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }
}

public sealed class WalletApiTests(WalletApiFactory factory)
    : ApiTestBase, IClassFixture<WalletApiFactory>
{
    private HttpClient Client => factory.CreateClient();

    [Fact]
    public async Task Given_a_new_wallet_When_money_is_deposited_Then_available_grows_and_the_ledger_is_balanced()
    {
        var walletId = await CreateWallet();

        var response = await Client.PostAsync(
            $"/api/wallets/{walletId}/deposits",
            Json(new { amount = 150m, currency = "USD", reference = "deposit:1" }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await ReadJson(response);
        Assert.Equal(150m, body.GetProperty("available").GetDecimal());
        Assert.Equal(2, body.GetProperty("entries").GetArrayLength());
    }

    [Fact]
    public async Task Given_a_wallet_with_less_money_When_more_is_held_Then_it_returns_400_with_insufficient_funds()
    {
        var walletId = await CreateWallet();
        await Client.PostAsync(
            $"/api/wallets/{walletId}/deposits",
            Json(new { amount = 10m, currency = "USD", reference = "deposit:2" }));

        var response = await Client.PostAsync(
            $"/api/wallets/{walletId}/holds",
            Json(new { amount = 500m, currency = "USD", reference = "reservation:2" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("wallet.insufficient_funds", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Given_a_wallet_in_usd_When_a_deposit_uses_eur_Then_it_returns_400_with_currency_mismatch()
    {
        var walletId = await CreateWallet();

        var response = await Client.PostAsync(
            $"/api/wallets/{walletId}/deposits",
            Json(new { amount = 5m, currency = "EUR", reference = "deposit:3" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("wallet.currency_mismatch", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Given_a_wallet_with_100_When_40_is_transferred_Then_available_is_60()
    {
        var walletId = await CreateWallet();
        await Client.PostAsync(
            $"/api/wallets/{walletId}/deposits",
            Json(new { amount = 100m, currency = "USD", reference = "deposit:4" }));

        var response = await Client.PostAsync(
            $"/api/wallets/{walletId}/transfers",
            Json(new
            {
                destinationWalletId = Guid.NewGuid(),
                amount = 40m,
                currency = "USD",
                reference = "transfer:4",
            }));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal(60m, body.GetProperty("available").GetDecimal());
        Assert.Equal(60m, body.GetProperty("total").GetDecimal());
    }

    [Fact]
    public async Task Given_an_unknown_wallet_When_it_is_read_Then_it_returns_404()
    {
        var response = await Client.GetAsync($"/api/wallets/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("wallet.not_found", body.GetProperty("code").GetString());
    }

    private async Task<Guid> CreateWallet()
    {
        var response = await Client.PostAsync(
            "/api/wallets",
            Json(new { ownerId = Guid.NewGuid(), ownerType = 1, currency = "USD" }));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }
}
