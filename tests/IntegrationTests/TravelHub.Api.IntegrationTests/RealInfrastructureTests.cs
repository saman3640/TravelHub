using System.Net;
using System.Text;
using BuildingBlocks.Caching;
using BuildingBlocks.Contracts;
using BuildingBlocks.Search;
using BuildingBlocks.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Reservation.Infrastructure.Search;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// Runs only when the matching environment variable points at a real service
/// (for example from docker compose: Redis on localhost:6379, RustFS on localhost:9000,
/// Elasticsearch on http://localhost:9200). Without it the test is skipped with a reason.
/// </summary>
public sealed class RealServiceFactAttribute : FactAttribute
{
    public RealServiceFactAttribute(string variable)
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variable)))
        {
            Skip = $"Set {variable} to run this test against the real service.";
        }
    }
}

public sealed class RealInfrastructureTests
{
    [RealServiceFact("TRAVELHUB_TEST_REDIS")]
    public async Task Given_real_redis_When_a_value_is_cached_removed_and_evicted_Then_it_roundtrips()
    {
        var connection = Environment.GetEnvironmentVariable("TRAVELHUB_TEST_REDIS")!;
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Redis:Enabled"] = "true",
                ["Redis:ConnectionString"] = connection,
                ["Redis:InstanceName"] = $"travelhub-test-{Guid.NewGuid():N}:",
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTravelHubCaching(configuration);
        using var provider = services.BuildServiceProvider();
        var cache = provider.GetRequiredService<ICacheService>();
        var key = CacheKeys.Tenant(Guid.NewGuid());

        Assert.Null(await cache.GetAsync<TenantState>(key));

        await cache.SetAsync(key, new TenantState("Active"), TimeSpan.FromMinutes(1));
        Assert.Equal("Active", (await cache.GetAsync<TenantState>(key))?.Status);

        await cache.RemoveAsync(key);
        Assert.Null(await cache.GetAsync<TenantState>(key));
    }

    [RealServiceFact("TRAVELHUB_TEST_MINIO")]
    public async Task Given_real_object_storage_When_a_pdf_is_uploaded_Then_the_presigned_url_returns_the_same_bytes()
    {
        var endpoint = Environment.GetEnvironmentVariable("TRAVELHUB_TEST_MINIO")!;
        var options = Options.Create(new StorageOptions
        {
            Enabled = true,
            Endpoint = endpoint,
            UseSsl = false,
            AccessKey = "travelhub",
            SecretKey = "travelhub-secret",
            Region = "us-east-1",
            Bucket = "visa-documents-test-" + Guid.NewGuid().ToString("N")[..12],
            PresignExpirySeconds = 120,
            MaxFileBytes = 1024 * 1024,
        });
        using var storage = new MinioDocumentStorage(options);
        var tenantId = Guid.NewGuid();
        var reservationId = Guid.NewGuid();
        var documentId = Guid.NewGuid();
        var content = Encoding.UTF8.GetBytes("%PDF-1.4 real object storage test");

        using var upload = new MemoryStream(content);
        var uploaded = await storage.UploadAsync(
            tenantId,
            reservationId,
            documentId,
            "application/pdf",
            upload,
            content.Length,
            CancellationToken.None);

        Assert.Equal(DocumentRules.BuildKey(tenantId, reservationId, documentId), uploaded.Key);
        Assert.Contains("X-Amz-Expires=120", uploaded.Url, StringComparison.Ordinal);

        var downloadUrl = await storage.CreateDownloadUrlAsync(tenantId, reservationId, documentId, CancellationToken.None);

        using var client = new HttpClient();
        var response = await client.GetAsync(downloadUrl.Url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(content, await response.Content.ReadAsByteArrayAsync());
    }

    [RealServiceFact("TRAVELHUB_TEST_ELASTICSEARCH")]
    public async Task Given_real_elasticsearch_When_documents_are_indexed_searched_updated_and_deleted_Then_the_tenant_filter_holds()
    {
        var url = Environment.GetEnvironmentVariable("TRAVELHUB_TEST_ELASTICSEARCH")!;
        var indexName = "reservations-test-" + Guid.NewGuid().ToString("N")[..12];
        using var httpClient = new HttpClient { BaseAddress = new Uri(url.TrimEnd('/') + "/") };
        using var index = new ElasticsearchReservationSearchIndex(
            httpClient,
            Options.Create(new SearchOptions { Enabled = true, Url = url, Index = indexName }),
            NullLogger<ElasticsearchReservationSearchIndex>.Instance);

        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var documentA = new ReservationSearchDocument(
            Guid.NewGuid(), tenantA, "RES-100", "guest-a@example.com", "Pending", 120.50m, "USD");
        var documentB = new ReservationSearchDocument(
            Guid.NewGuid(), tenantB, "RES-200", "guest-b@example.com", "Pending", 80m, "EUR");

        try
        {
            await index.IndexAsync(documentA, CancellationToken.None);
            await index.IndexAsync(documentB, CancellationToken.None);

            var tenantAResults = await index.SearchAsync(tenantA, null, CancellationToken.None);
            Assert.Equal(documentA, Assert.Single(tenantAResults));

            var textResults = await index.SearchAsync(tenantA, "RES-100", CancellationToken.None);
            Assert.Equal(documentA, Assert.Single(textResults));

            await index.IndexAsync(documentA with { Status = "Confirmed" }, CancellationToken.None);
            var updated = await index.SearchAsync(tenantA, "guest-a@example.com", CancellationToken.None);
            Assert.Equal("Confirmed", Assert.Single(updated).Status);

            await index.DeleteAsync(documentA.Id, CancellationToken.None);
            Assert.Empty(await index.SearchAsync(tenantA, null, CancellationToken.None));
            Assert.Single(await index.SearchAsync(tenantB, null, CancellationToken.None));
        }
        finally
        {
            await httpClient.DeleteAsync(indexName);
        }
    }

    private sealed record TenantState(string Status);
}
