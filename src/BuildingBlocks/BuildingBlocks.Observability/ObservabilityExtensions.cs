using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Enrichers.Span;
using Serilog.Events;
using Serilog.Sinks.OpenTelemetry;

namespace BuildingBlocks.Observability;

public static class ObservabilityExtensions
{
    /// <summary>
    /// Structured console logs for every service. When <c>Observability:Enabled</c> is true,
    /// logs, traces and metrics also go to the OTLP collector, which fans them out to
    /// Tempo (traces), Prometheus (metrics) and Elasticsearch (logs).
    /// </summary>
    public static WebApplicationBuilder AddTravelHubObservability(
        this WebApplicationBuilder builder,
        string serviceName)
    {
        var section = builder.Configuration.GetSection(ObservabilityOptions.SectionName);
        var options = section.Get<ObservabilityOptions>() ?? new ObservabilityOptions();

        builder.Services.Configure<ObservabilityOptions>(section);

        builder.Host.UseSerilog((context, _, configuration) =>
        {
            configuration
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.WithSpan()
                .WriteTo.Console(
                    outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} trace={TraceId} span={SpanId}{NewLine}{Exception}",
                    formatProvider: CultureInfo.InvariantCulture);

            if (!options.Enabled)
            {
                return;
            }

            configuration.WriteTo.OpenTelemetry(otlp =>
            {
                otlp.Endpoint = options.OtlpEndpoint;
                otlp.Protocol = OtlpProtocol.Grpc;
                otlp.ResourceAttributes = new Dictionary<string, object>
                {
                    ["service.name"] = serviceName,
                    ["deployment.environment"] = context.HostingEnvironment.EnvironmentName,
                };
            });
        });

        if (!options.Enabled)
        {
            return builder;
        }

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName, serviceVersion: "1.0.0"))
            .WithTracing(tracing => tracing
                .SetSampler(new TraceIdRatioBasedSampler(options.SamplingRatio))
                .AddSource(TravelHubDiagnostics.ActivitySourceName)
                .AddSource("MassTransit")
                .AddAspNetCoreInstrumentation(instrumentation => instrumentation.RecordException = true)
                .AddHttpClientInstrumentation()
                .AddOtlpExporter(exporter => exporter.Endpoint = new Uri(options.OtlpEndpoint)))
            .WithMetrics(metrics => metrics
                .AddMeter(TravelHubDiagnostics.MeterName)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddOtlpExporter(exporter => exporter.Endpoint = new Uri(options.OtlpEndpoint)));

        return builder;
    }
}
