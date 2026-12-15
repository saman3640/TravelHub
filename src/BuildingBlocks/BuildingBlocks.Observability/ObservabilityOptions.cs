namespace BuildingBlocks.Observability;

public sealed class ObservabilityOptions
{
    public const string SectionName = "Observability";

    /// <summary>
    /// When false, logs still go to the console but no OTLP exporter is started.
    /// Tests and local runs without a collector keep this false.
    /// </summary>
    public bool Enabled { get; set; }

    public string OtlpEndpoint { get; set; } = "http://localhost:4317";

    /// <summary>1.0 means every trace is exported; 0.1 keeps one in ten.</summary>
    public double SamplingRatio { get; set; } = 1.0;
}
