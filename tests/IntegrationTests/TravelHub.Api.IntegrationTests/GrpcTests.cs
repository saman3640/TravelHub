using System.Net.Http.Json;
using Grpc.Net.Client;
using TravelHub.Grpc.Organization;
using TravelHub.Grpc.Wallet;
using OrganizationTenantDirectory = TravelHub.Grpc.Organization.TenantDirectory;
using WalletLedger = TravelHub.Grpc.Wallet.WalletLedger;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// The real gRPC stack over the in-memory test server: generated client, HTTP/2,
/// protobuf. The same handlers that answer REST answer these calls.
/// </summary>
[Collection(PostgresTestGroup.Name)]
public sealed class GrpcTests : ApiTestBase
{
    private readonly PostgresFixture _postgres;

    public GrpcTests(PostgresFixture postgres) => _postgres = postgres;

    [PostgresFact]
    public async Task Given_a_wallet_When_its_balance_is_read_over_grpc_Then_money_is_a_string()
    {
        using var factory = new WalletApiFactory(_postgres.ConnectionString);
        using var channel = Channel(factory);
        var client = new WalletLedger.WalletLedgerClient(channel);

        var walletId = await CreateWallet(factory);
        await Deposit(factory, walletId, 150m, "grpc:1");

        var reply = await client.GetBalanceAsync(new GetBalanceRequest { WalletId = walletId.ToString() });

        Assert.Equal(walletId.ToString(), reply.WalletId);
        Assert.Equal("150.00", reply.Available);
        Assert.Equal("USD", reply.Currency);
    }

    [PostgresFact]
    public async Task Given_a_wallet_When_the_balance_is_watched_Then_a_server_stream_sends_updates()
    {
        using var factory = new WalletApiFactory(_postgres.ConnectionString);
        using var channel = Channel(factory);
        var client = new WalletLedger.WalletLedgerClient(channel);

        var walletId = await CreateWallet(factory);
        await Deposit(factory, walletId, 20m, "grpc:2");

        using var call = client.WatchBalance(new WatchBalanceRequest
        {
            WalletId = walletId.ToString(),
            MaxUpdates = 1,
        });

        var hasMessage = await call.ResponseStream.MoveNext(CancellationToken.None);

        Assert.True(hasMessage);
        Assert.Equal("20.00", call.ResponseStream.Current.Available);
        Assert.Equal(1, call.ResponseStream.Current.Sequence);
    }

    [PostgresFact]
    public async Task Given_two_streamed_checks_When_they_are_sent_on_one_connection_Then_each_gets_an_answer()
    {
        using var factory = new WalletApiFactory(_postgres.ConnectionString);
        using var channel = Channel(factory);
        var client = new WalletLedger.WalletLedgerClient(channel);

        var source = await CreateWallet(factory);
        var destination = await CreateWallet(factory);
        await Deposit(factory, source, 100m, "grpc:3");

        using var call = client.CheckTransfers();

        await call.RequestStream.WriteAsync(new CheckTransferRequest
        {
            SourceWalletId = source.ToString(),
            DestinationWalletId = destination.ToString(),
            Amount = "40",
            Currency = "USD",
        });

        await call.RequestStream.WriteAsync(new CheckTransferRequest
        {
            SourceWalletId = source.ToString(),
            DestinationWalletId = destination.ToString(),
            Amount = "400",
            Currency = "USD",
        });

        await call.RequestStream.CompleteAsync();

        Assert.True(await call.ResponseStream.MoveNext(CancellationToken.None));
        Assert.True(call.ResponseStream.Current.Accepted);

        Assert.True(await call.ResponseStream.MoveNext(CancellationToken.None));
        Assert.False(call.ResponseStream.Current.Accepted);
        Assert.Equal("insufficient_funds", call.ResponseStream.Current.Reason);
    }

    [PostgresFact]
    public async Task Given_two_tenants_When_the_directory_is_streamed_Then_both_arrive()
    {
        using var factory = new OrganizationApiFactory(_postgres.ConnectionString);
        using var channel = Channel(factory);
        var client = new OrganizationTenantDirectory.TenantDirectoryClient(channel);

        var gsaId = await CreateGsa(factory);
        var first = await CreateTenant(factory, gsaId, "GRPC-1");
        await CreateTenant(factory, gsaId, "GRPC-2");

        var single = await client.GetTenantAsync(new GetTenantRequest { TenantId = first.ToString() });
        Assert.Equal(first.ToString(), single.TenantId);

        using var call = client.StreamTenants(new StreamTenantsRequest
        {
            GsaId = gsaId.ToString(),
            PageSize = 10,
        });

        var seen = new List<string>();

        while (await call.ResponseStream.MoveNext(CancellationToken.None))
        {
            seen.Add(call.ResponseStream.Current.TenantId);
        }

        Assert.Equal(2, seen.Count);
    }

    private static GrpcChannel Channel<TEntryPoint>(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<TEntryPoint> factory)
        where TEntryPoint : class =>
        GrpcChannel.ForAddress(
            factory.Server.BaseAddress,
            new GrpcChannelOptions { HttpHandler = factory.Server.CreateHandler() });

    private static async Task<Guid> CreateWallet<TEntryPoint>(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<TEntryPoint> factory)
        where TEntryPoint : class
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/wallets",
            new { ownerId = Guid.NewGuid(), ownerType = 1, currency = "USD" });

        response.EnsureSuccessStatusCode();

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }

    private static async Task Deposit<TEntryPoint>(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<TEntryPoint> factory,
        Guid walletId,
        decimal amount,
        string reference)
        where TEntryPoint : class
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/wallets/{walletId}/deposits")
        {
            Content = Json(new { amount, currency = "USD", reference }),
        };
        request.Headers.Add("Idempotency-Key", reference);

        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }

    private static async Task<Guid> CreateGsa<TEntryPoint>(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<TEntryPoint> factory)
        where TEntryPoint : class
    {
        using var client = factory.CreateClient();
        var code = "GRPC-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        var response = await client.PostAsJsonAsync("/api/gsas", new { name = "GSA " + code, code });

        response.EnsureSuccessStatusCode();

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateTenant<TEntryPoint>(
        Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<TEntryPoint> factory,
        Guid gsaId,
        string code)
        where TEntryPoint : class
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            $"/api/gsas/{gsaId}/tenants",
            new
            {
                code = code + "-" + Guid.NewGuid().ToString("N")[..6],
                name = "Tenant " + code,
                contact = new { email = "ops@example.com", phone = "+989121234567", address = "Tehran" },
            });

        response.EnsureSuccessStatusCode();

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }
}
