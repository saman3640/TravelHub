using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Caching;

public static class CachingExtensions
{
    /// <summary>
    /// Uses Redis when <c>Redis:Enabled</c> is true and an in-process distributed cache
    /// otherwise. Callers talk to <see cref="ICacheService"/> either way.
    /// </summary>
    public static IServiceCollection AddTravelHubCaching(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(CacheOptions.SectionName);
        var options = section.Get<CacheOptions>() ?? new CacheOptions();

        services.Configure<CacheOptions>(section);

        if (options.Enabled)
        {
            services.AddStackExchangeRedisCache(redis =>
            {
                redis.Configuration = options.ConnectionString;
                redis.InstanceName = options.InstanceName;
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        services.AddSingleton<ICacheService, DistributedCacheService>();

        return services;
    }
}
