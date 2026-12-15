namespace BuildingBlocks.Caching;

/// <summary>
/// Cache-aside helper on top of IDistributedCache. A cache outage is treated as a
/// miss: the database still answers and the request succeeds.
/// </summary>
public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;

    Task SetAsync<T>(string key, T value, TimeSpan lifetime, CancellationToken cancellationToken = default) where T : class;

    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the cached value, or calls <paramref name="factory"/> once while other
    /// callers with the same key wait (stampede protection).
    /// </summary>
    Task<T?> GetOrSetAsync<T>(
        string key,
        TimeSpan lifetime,
        Func<CancellationToken, Task<T?>> factory,
        CancellationToken cancellationToken = default) where T : class;
}
