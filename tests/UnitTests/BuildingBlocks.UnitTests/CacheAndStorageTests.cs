using System.Text;
using BuildingBlocks.Caching;
using BuildingBlocks.Domain.Exceptions;
using BuildingBlocks.Storage;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.UnitTests;

public sealed class CacheServiceTests
{
    private static DistributedCacheService CreateService(IDistributedCache? cache = null) =>
        new(
            cache ?? new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions())),
            NullLogger<DistributedCacheService>.Instance);

    [Fact]
    public async Task Given_no_entry_When_GetOrSet_is_called_Then_the_factory_runs_and_the_value_is_cached()
    {
        var service = CreateService();
        var calls = 0;

        var first = await service.GetOrSetAsync("tenant:1", TimeSpan.FromMinutes(5), _ =>
        {
            calls++;
            return Task.FromResult<TenantSample?>(new TenantSample("Active"));
        });
        var second = await service.GetOrSetAsync("tenant:1", TimeSpan.FromMinutes(5), _ =>
        {
            calls++;
            return Task.FromResult<TenantSample?>(new TenantSample("Suspended"));
        });

        Assert.Equal(1, calls);
        Assert.Equal("Active", first!.Status);
        Assert.Equal("Active", second!.Status);
    }

    [Fact]
    public async Task Given_a_cached_entry_When_it_is_removed_Then_the_factory_runs_again()
    {
        var service = CreateService();
        await service.SetAsync("tenant:2", new TenantSample("Active"), TimeSpan.FromMinutes(5));

        await service.RemoveAsync("tenant:2");

        Assert.Null(await service.GetAsync<TenantSample>("tenant:2"));
    }

    [Fact]
    public async Task Given_a_missing_key_When_many_callers_ask_at_once_Then_the_factory_runs_once()
    {
        var service = CreateService();
        var calls = 0;

        var tasks = Enumerable.Range(0, 12).Select(_ => service.GetOrSetAsync(
            "tenant:3",
            TimeSpan.FromMinutes(5),
            async token =>
            {
                Interlocked.Increment(ref calls);
                await Task.Delay(30, token);
                return new TenantSample("Active");
            }));

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, calls);
        Assert.All(results, result => Assert.Equal("Active", result!.Status));
    }

    [Fact]
    public async Task Given_a_broken_cache_When_a_read_fails_Then_it_is_treated_as_a_miss()
    {
        var service = CreateService(new ThrowingDistributedCache());

        Assert.Null(await service.GetAsync<TenantSample>("tenant:4"));
    }

    [Fact]
    public async Task Given_a_broken_cache_When_a_write_fails_Then_the_caller_does_not_throw()
    {
        var service = CreateService(new ThrowingDistributedCache());

        await service.SetAsync("tenant:5", new TenantSample("Active"), TimeSpan.FromMinutes(5));
        await service.RemoveAsync("tenant:5");
    }

    [Fact]
    public void Given_caching_disabled_When_services_are_registered_Then_the_cache_service_resolves()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Redis:Enabled"] = "false" })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddTravelHubCaching(configuration);

        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<ICacheService>());
    }

    private sealed record TenantSample(string Status);

    private sealed class ThrowingDistributedCache : IDistributedCache
    {
        public byte[]? Get(string key) => throw new InvalidOperationException("cache down");

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default) =>
            throw new InvalidOperationException("cache down");

        public void Refresh(string key) => throw new InvalidOperationException("cache down");

        public Task RefreshAsync(string key, CancellationToken token = default) =>
            throw new InvalidOperationException("cache down");

        public void Remove(string key) => throw new InvalidOperationException("cache down");

        public Task RemoveAsync(string key, CancellationToken token = default) =>
            throw new InvalidOperationException("cache down");

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options) =>
            throw new InvalidOperationException("cache down");

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default) =>
            throw new InvalidOperationException("cache down");
    }
}

public sealed class DocumentRulesTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ReservationId = Guid.NewGuid();

    [Theory]
    [InlineData("application/pdf")]
    [InlineData("image/jpeg")]
    [InlineData("image/png")]
    [InlineData("application/pdf; charset=binary")]
    public void Given_an_allowed_type_When_validated_Then_it_passes(string contentType) =>
        DocumentRules.Validate(contentType, 1024);

    [Fact]
    public void Given_an_exe_When_validated_Then_it_is_rejected_with_a_code()
    {
        var error = Assert.Throws<DomainException>(() =>
            DocumentRules.Validate("application/x-msdownload", 1024));

        Assert.Equal("document.type_not_allowed", error.Code);
    }

    [Fact]
    public void Given_an_empty_file_When_validated_Then_it_is_rejected()
    {
        var error = Assert.Throws<DomainException>(() =>
            DocumentRules.Validate("application/pdf", 0));

        Assert.Equal("document.empty", error.Code);
    }

    [Fact]
    public void Given_a_large_file_When_validated_Then_it_is_rejected()
    {
        var error = Assert.Throws<DomainException>(() =>
            DocumentRules.Validate("application/pdf", 6 * 1024 * 1024));

        Assert.Equal("document.too_large", error.Code);
    }

    [Fact]
    public void Given_ids_When_a_key_is_built_Then_it_starts_with_the_tenant_and_the_reservation()
    {
        var key = DocumentRules.BuildKey(TenantId, ReservationId, Guid.Empty);

        Assert.Equal($"tenant/{TenantId}/reservation/{ReservationId}/{Guid.Empty}", key);
    }
}

public sealed class MinioDocumentStorageTests
{
    private static MinioDocumentStorage CreateStorage(int expirySeconds = 300) =>
        new(Options.Create(new StorageOptions
        {
            Enabled = true,
            Endpoint = "localhost:9000",
            UseSsl = false,
            AccessKey = "travelhub",
            SecretKey = "travelhub-secret",
            Region = "us-east-1",
            Bucket = "visa-documents",
            PresignExpirySeconds = expirySeconds,
        }));

    [Fact]
    public async Task Given_an_object_When_a_download_url_is_created_Then_it_is_presigned_with_the_configured_expiry()
    {
        using var storage = CreateStorage(120);
        var tenantId = Guid.NewGuid();
        var reservationId = Guid.NewGuid();
        var documentId = Guid.NewGuid();

        var result = await storage.CreateDownloadUrlAsync(tenantId, reservationId, documentId, CancellationToken.None);

        Assert.Equal(DocumentRules.BuildKey(tenantId, reservationId, documentId), result.Key);
        Assert.Equal(120, result.ExpiresInSeconds);
        Assert.Contains("/visa-documents/tenant/" + tenantId, result.Url, StringComparison.Ordinal);
        Assert.Contains("X-Amz-Expires=120", result.Url, StringComparison.Ordinal);
        Assert.Contains("X-Amz-Signature=", result.Url, StringComparison.Ordinal);
        Assert.DoesNotContain("travelhub-secret", result.Url, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Given_a_forbidden_type_When_uploading_Then_it_is_rejected_before_any_storage_call()
    {
        using var storage = CreateStorage();
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("MZ"));

        var error = await Assert.ThrowsAsync<DomainException>(() => storage.UploadAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "application/x-msdownload",
            content,
            content.Length,
            CancellationToken.None));

        Assert.Equal("document.type_not_allowed", error.Code);
    }
}
