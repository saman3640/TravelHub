using System.Net;
using System.Net.Http.Json;
using BuildingBlocks.Security;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// Money behaviour against a real PostgreSQL: a retry must not move money twice, a
/// transfer must credit the other side, a reversal must stay visible in the ledger, and
/// a declined payment must not touch a wallet.
/// </summary>
[Collection(PostgresTestGroup.Name)]
public sealed class WalletPaymentTests : ApiTestBase, IDisposable
{
    private readonly WalletApiFactory _factory;

    public WalletPaymentTests(PostgresFixture postgres) =>
        _factory = new WalletApiFactory(postgres.ConnectionString);

    public void Dispose() => _factory.Dispose();

    private HttpClient Client => _factory.CreateClient();

    [PostgresFact]
    public async Task Given_the_same_idempotency_key_When_a_deposit_is_repeated_Then_the_balance_grows_once()
    {
        var walletId = await CreateWallet();
        const string key = "retry-deposit-1";
        var body = new { amount = 150m, currency = "USD", reference = "deposit:idem-1" };

        var first = await PostWithKey(Client, $"/api/wallets/{walletId}/deposits", body, key);
        var second = await PostWithKey(Client, $"/api/wallets/{walletId}/deposits", body, key);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        var firstBody = await ReadJson(first);
        var secondBody = await ReadJson(second);

        // The stored answer comes back, entry by entry.
        Assert.Equal(150m, firstBody.GetProperty("available").GetDecimal());
        Assert.Equal(2, secondBody.GetProperty("entries").GetArrayLength());

        var stored = await ReadJson(await Client.GetAsync($"/api/wallets/{walletId}"));
        Assert.Equal(150m, stored.GetProperty("available").GetDecimal());
    }

    [PostgresFact]
    public async Task Given_the_same_key_with_a_different_body_When_it_is_sent_Then_it_returns_409()
    {
        var walletId = await CreateWallet();
        const string key = "reused-key-1";

        await PostWithKey(
            Client,
            $"/api/wallets/{walletId}/deposits",
            new { amount = 10m, currency = "USD", reference = "deposit:reuse-1" },
            key);

        var response = await PostWithKey(
            Client,
            $"/api/wallets/{walletId}/deposits",
            new { amount = 20m, currency = "USD", reference = "deposit:reuse-2" },
            key);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("idempotency.key_conflict", body.GetProperty("code").GetString());
    }

    [PostgresFact]
    public async Task Given_no_idempotency_key_When_a_deposit_is_sent_Then_it_returns_400()
    {
        var walletId = await CreateWallet();

        var response = await Client.PostAsync(
            $"/api/wallets/{walletId}/deposits",
            Json(new { amount = 10m, currency = "USD", reference = "deposit:no-key" }));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("idempotency.key_required", body.GetProperty("code").GetString());
    }

    [PostgresFact]
    public async Task Given_two_wallets_When_money_is_transferred_Then_both_sides_change()
    {
        var source = await CreateWallet();
        var destination = await CreateWallet();

        await PostWithKey(
            Client,
            $"/api/wallets/{source}/deposits",
            new { amount = 100m, currency = "USD", reference = "deposit:transfer-source" });

        var response = await PostWithKey(
            Client,
            $"/api/wallets/{source}/transfers",
            new
            {
                destinationWalletId = destination,
                amount = 40m,
                currency = "USD",
                reference = "transfer:1",
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var credited = await ReadJson(await Client.GetAsync($"/api/wallets/{destination}"));
        Assert.Equal(40m, credited.GetProperty("available").GetDecimal());
    }

    [PostgresFact]
    public async Task Given_a_deposit_When_it_is_reversed_Then_the_money_returns_and_a_second_reversal_fails()
    {
        var walletId = await CreateWallet();

        await PostWithKey(
            Client,
            $"/api/wallets/{walletId}/deposits",
            new { amount = 100m, currency = "USD", reference = "deposit:reverse-1" });

        var reversal = await PostWithKey(
            Client,
            $"/api/wallets/{walletId}/reversals",
            new { reference = "deposit:reverse-1" });

        Assert.Equal(HttpStatusCode.OK, reversal.StatusCode);

        var body = await ReadJson(reversal);
        Assert.Equal(0m, body.GetProperty("available").GetDecimal());

        // Original pair plus the reversal pair: nothing is deleted.
        Assert.Equal(4, body.GetProperty("entries").GetArrayLength());

        var twice = await PostWithKey(
            Client,
            $"/api/wallets/{walletId}/reversals",
            new { reference = "deposit:reverse-1" });

        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);
        var error = await ReadJson(twice);
        Assert.Equal("wallet.already_reversed", error.GetProperty("code").GetString());
    }

    [PostgresFact]
    public async Task Given_a_manual_payment_When_the_simulator_accepts_Then_it_is_succeeded()
    {
        var response = await PostWithKey(
            Client,
            "/api/payments",
            new { tenantId = Guid.NewGuid(), amount = 250m, currency = "USD" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        Assert.Equal("Succeeded", body.GetProperty("status").GetString());
        Assert.StartsWith("SIM-", body.GetProperty("providerReference").GetString());
        Assert.Equal(1, body.GetProperty("attempts").GetArrayLength());
    }

    [PostgresFact]
    public async Task Given_an_amount_ending_in_99_When_the_simulator_declines_Then_the_payment_failed()
    {
        var response = await PostWithKey(
            Client,
            "/api/payments",
            new { tenantId = Guid.NewGuid(), amount = 99.99m, currency = "USD" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        Assert.Equal("Failed", body.GetProperty("status").GetString());
        Assert.False(body.GetProperty("attempts")[0].GetProperty("succeeded").GetBoolean());
    }

    [PostgresFact]
    public async Task Given_wallets_When_the_list_is_requested_Then_it_returns_a_page_without_a_translation_error()
    {
        var ownerId = Guid.NewGuid();
        var created = await Client.PostAsJsonAsync(
            "/api/wallets",
            new { ownerId, ownerType = 1, currency = "USD" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var walletId = (await ReadJson(created)).GetProperty("id").GetGuid();

        // Filter by owner so old rows from earlier runs on a shared database cannot push it out.
        var response = await Client.GetAsync($"/api/wallets?ownerId={ownerId}&page=1&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Contains(
            body.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()),
            id => id == walletId);
    }

    [PostgresFact]
    public async Task Given_a_tenant_token_When_it_touches_another_tenants_wallet_Then_it_returns_404()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var walletA = await CreateWallet(tenantA);
        var walletB = await CreateWallet(tenantB);

        var own = await SendAsTenant(
            HttpMethod.Get, $"/api/wallets/{walletA}", tenantA, [Permissions.WalletRead]);
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);

        var otherGet = await SendAsTenant(
            HttpMethod.Get, $"/api/wallets/{walletB}", tenantA, [Permissions.WalletRead]);
        Assert.Equal(HttpStatusCode.NotFound, otherGet.StatusCode);

        var deposit = await SendAsTenant(
            HttpMethod.Post,
            $"/api/wallets/{walletB}/deposits",
            tenantA,
            [Permissions.WalletRead, Permissions.WalletOperate],
            new { amount = 10m, currency = "USD", reference = "deposit:idor-1" },
            $"idor-{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, deposit.StatusCode);

        var list = await SendAsTenant(
            HttpMethod.Get, "/api/wallets?page=1&pageSize=100", tenantA, [Permissions.WalletRead]);
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        var items = (await ReadJson(list)).GetProperty("items").EnumerateArray().ToList();
        Assert.Contains(items, item => item.GetProperty("id").GetGuid() == walletA);
        Assert.All(items, item => Assert.Equal(tenantA, item.GetProperty("ownerId").GetGuid()));
    }

    [PostgresFact]
    public async Task Given_a_tenant_token_When_it_reads_another_tenants_payment_Then_it_returns_404()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var created = await PostWithKey(
            Client,
            "/api/payments",
            new { tenantId = tenantA, amount = 40m, currency = "USD" });
        var paymentId = (await ReadJson(created)).GetProperty("id").GetGuid();

        var otherGet = await SendAsTenant(
            HttpMethod.Get, $"/api/payments/{paymentId}", tenantB, [Permissions.PaymentRead]);
        Assert.Equal(HttpStatusCode.NotFound, otherGet.StatusCode);

        var otherList = await SendAsTenant(
            HttpMethod.Get, $"/api/payments?tenantId={tenantA}", tenantB, [Permissions.PaymentRead]);
        Assert.Equal(HttpStatusCode.NotFound, otherList.StatusCode);

        var otherCreate = await SendAsTenant(
            HttpMethod.Post,
            "/api/payments",
            tenantB,
            [Permissions.PaymentRead, Permissions.PaymentCreate],
            new { tenantId = tenantA, amount = 10m, currency = "USD" },
            $"idor-pay-{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, otherCreate.StatusCode);
    }

    private async Task<HttpResponseMessage> SendAsTenant(
        HttpMethod method,
        string url,
        Guid tenantId,
        string[] permissions,
        object? body = null,
        string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(method, url).WithIdentity(tenantId, permissions);

        if (body is not null)
        {
            request.Content = Json(body);
        }

        if (idempotencyKey is not null)
        {
            request.Headers.Add("Idempotency-Key", idempotencyKey);
        }

        return await Client.SendAsync(request);
    }

    private async Task<Guid> CreateWallet(Guid? ownerId = null)
    {
        var response = await Client.PostAsJsonAsync(
            "/api/wallets",
            new { ownerId = ownerId ?? Guid.NewGuid(), ownerType = 1, currency = "USD" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }
}
