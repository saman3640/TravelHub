using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Organization.Api;
using Organization.Infrastructure;
using Reservation.Api;
using Reservation.Infrastructure;
using Testcontainers.PostgreSql;
using Wallet.Api;
using Wallet.Infrastructure;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// A real PostgreSQL database for the tests, never the EF in-memory provider.
/// Two ways to get one:
///   1. TRAVELHUB_TEST_DB = connection string of a running PostgreSQL (local or CI service).
///   2. TRAVELHUB_TESTCONTAINERS = true, plus a reachable Docker registry.
/// With neither, the tests are skipped and say why. See docs/learning/entity-framework-core.md.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private PostgreSqlContainer? _container;
    private string? _connectionString;

    public string ConnectionString =>
        _connectionString ?? throw new InvalidOperationException("No PostgreSQL is configured for the tests.");

    public async Task InitializeAsync()
    {
        _connectionString = Environment.GetEnvironmentVariable("TRAVELHUB_TEST_DB");

        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            _container = new PostgreSqlBuilder("postgres:17-alpine").Build();
            await _container.StartAsync();
            _connectionString = _container.GetConnectionString();
        }

        var organizationOptions = new DbContextOptionsBuilder<OrganizationDbContext>();
        organizationOptions.UseOrganizationDatabase(ConnectionString);
        await using var organization = new OrganizationDbContext(organizationOptions.Options);
        await organization.Database.MigrateAsync();
        // A reused database must start clean, or a unique code from an older run fails the test.
        await organization.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE organization_users, tenants, gsas CASCADE");

        var walletOptions = new DbContextOptionsBuilder<WalletDbContext>();
        walletOptions.UseWalletDatabase(ConnectionString);
        await using var wallet = new WalletDbContext(walletOptions.Options);
        await wallet.Database.MigrateAsync();
        await wallet.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE outbox_messages, payment_attempts, payments, idempotency_records, wallet_ledger_entries, wallets CASCADE");

        var reservationOptions = new DbContextOptionsBuilder<ReservationDbContext>();
        reservationOptions.UseReservationDatabase(ConnectionString);
        await using var reservation = new ReservationDbContext(reservationOptions.Options);
        await reservation.Database.MigrateAsync();
        await reservation.Database.ExecuteSqlRawAsync("TRUNCATE TABLE inbox_messages, reservation_items, reservations CASCADE");
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
        }
    }
}

/// <summary>
/// A test that needs PostgreSQL. It is skipped only when no database is configured,
/// so the reason is visible instead of a password prompt or a container download error.
/// </summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        var hasExternalDatabase = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TRAVELHUB_TEST_DB"));
        var useContainers = Environment.GetEnvironmentVariable("TRAVELHUB_TESTCONTAINERS") == "true";

        if (!hasExternalDatabase && !useContainers)
        {
            Skip = "PostgreSQL test: set TRAVELHUB_TEST_DB or TRAVELHUB_TESTCONTAINERS=true to run it.";
        }
    }
}

public sealed class OrganizationApiFactory(string connectionString) : WebApplicationFactory<OrganizationApiEntryPoint>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Organization", connectionString);
        builder.ConfigureTestServices(services => services.UseTestAuthentication());
    }
}

public sealed class ReservationApiFactory(string connectionString) : WebApplicationFactory<ReservationApiEntryPoint>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Reservation", connectionString);
        builder.UseSetting("Messaging:Transport", "InMemory");
        builder.ConfigureTestServices(services => services.UseTestAuthentication());
    }
}

public sealed class WalletApiFactory(string connectionString) : WebApplicationFactory<WalletApiEntryPoint>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Wallet", connectionString);
        builder.UseSetting("Messaging:Transport", "InMemory");
        builder.ConfigureTestServices(services => services.UseTestAuthentication());
    }
}

public abstract class ApiTestBase
{
    protected static async Task<JsonElement> ReadJson(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    protected static JsonContent Json(object payload) => JsonContent.Create(payload);

    /// <summary>A money request needs a key. Each call gets a fresh one unless a test reuses it.</summary>
    protected static Task<HttpResponseMessage> PostWithKey(
        HttpClient client,
        string url,
        object body,
        string? idempotencyKey = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = Json(body) };
        request.Headers.Add("Idempotency-Key", idempotencyKey ?? Guid.NewGuid().ToString("N"));

        return client.SendAsync(request);
    }
}
