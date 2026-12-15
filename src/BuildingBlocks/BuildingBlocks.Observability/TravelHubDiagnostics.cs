using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace BuildingBlocks.Observability;

/// <summary>
/// One ActivitySource and one Meter for the whole solution. Auto-instrumentation covers
/// HTTP, gRPC and MassTransit; these names cover the spans and counters written by hand.
/// </summary>
public static class TravelHubDiagnostics
{
    public const string ActivitySourceName = "TravelHub";

    public const string MeterName = "TravelHub";

    public static readonly ActivitySource ActivitySource = new(ActivitySourceName, "1.0.0");

    public static readonly Meter Meter = new(MeterName, "1.0.0");
}
