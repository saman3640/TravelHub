namespace BuildingBlocks.Caching;

/// <summary>One place for cache key shapes, so the writer and the invalidator cannot drift.</summary>
public static class CacheKeys
{
    public static string Tenant(Guid tenantId) => $"tenant:{tenantId}";
}
