namespace BuildingBlocks.Caching;

/// <summary>
/// Redis settings. When <see cref="Enabled"/> is false the service uses an in-process
/// distributed cache, so local runs and tests need no Redis server.
/// </summary>
public sealed class CacheOptions
{
    public const string SectionName = "Redis";

    public bool Enabled { get; set; }

    public string ConnectionString { get; set; } = "localhost:6379";

    /// <summary>Prefix of every key, so several services can share one Redis.</summary>
    public string InstanceName { get; set; } = "travelhub:";

    public int DefaultTtlSeconds { get; set; } = 300;
}
