namespace BuildingBlocks.ServiceDiscovery;

/// <summary>
/// Consul settings of one service. When <see cref="Enabled"/> is false the service runs
/// without Consul, which is the default for local runs and tests.
/// </summary>
public sealed class ConsulOptions
{
    public const string SectionName = "Consul";

    public bool Enabled { get; set; }

    public string Address { get; set; } = "http://localhost:8500";

    /// <summary>Address other services use to reach this service. Defaults to Service:Address or localhost.</summary>
    public string? ServiceAddress { get; set; }

    /// <summary>Port other services use to reach this service. Defaults to Service:Port or ASPNETCORE_HTTP_PORTS or 8080.</summary>
    public int? ServicePort { get; set; }

    public string HealthCheckPath { get; set; } = "/health";
}
