using System.Net;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// Kubernetes probes use /health/live and /health/ready. The live probe must answer
/// without touching dependencies; the ready probe runs the database check.
/// </summary>
[Collection(PostgresTestGroup.Name)]
public sealed class HealthEndpointTests(PostgresFixture postgres)
{
    [PostgresFact]
    public async Task Given_organization_api_When_live_and_ready_are_called_Then_both_are_healthy()
    {
        using var factory = new OrganizationApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        var live = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);
        Assert.Equal("Healthy", await live.Content.ReadAsStringAsync());

        var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        Assert.Equal("Healthy", await ready.Content.ReadAsStringAsync());
    }

    [PostgresFact]
    public async Task Given_wallet_api_When_ready_is_called_Then_the_database_check_passes()
    {
        using var factory = new WalletApiFactory(postgres.ConnectionString);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
