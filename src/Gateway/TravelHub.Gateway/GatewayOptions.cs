namespace TravelHub.Gateway;

public sealed class GatewayOptions
{
    public const string SectionName = "Gateway";

    /// <summary>Read destinations from Consul when true; use StaticDestinations when false.</summary>
    public bool ConsulEnabled { get; set; }

    public string ConsulAddress { get; set; } = "http://localhost:8500";

    public int RefreshSeconds { get; set; } = 5;

    /// <summary>Rate limit policy that every proxy route uses: fixed, sliding or concurrency.</summary>
    public string DefaultRateLimiterPolicy { get; set; } = "sliding";

    public int FixedWindowPermitLimit { get; set; } = 30;

    public int FixedWindowSeconds { get; set; } = 60;

    public int SlidingPermitLimit { get; set; } = 60;

    public int SlidingWindowSeconds { get; set; } = 10;

    public List<GatewayServiceOptions> Services { get; set; } = [];

    /// <summary>Fallback destinations per service name, used when Consul is off.</summary>
    public Dictionary<string, string[]> StaticDestinations { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class GatewayServiceOptions
{
    public string Name { get; set; } = string.Empty;

    public string[] Prefixes { get; set; } = [];
}
