using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BuildingBlocks.ServiceDiscovery;

/// <summary>
/// Registers the service in Consul when the host starts and removes it when the host
/// stops. Consul calls the HTTP health check of the service on an interval and stops
/// routing to it when the check fails.
/// </summary>
public sealed partial class ConsulServiceRegistration(
    string serviceName,
    IOptions<ConsulOptions> options,
    IHttpClientFactory httpClientFactory,
    IConfiguration configuration,
    ILogger<ConsulServiceRegistration> logger) : IHostedService
{
    private string? _registrationId;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;

        if (!settings.Enabled)
        {
            return;
        }

        var address = settings.ServiceAddress
            ?? configuration["Service:Address"]
            ?? "localhost";
        var port = settings.ServicePort
            ?? ParsePort(configuration["Service:Port"])
            ?? ParsePort(configuration["ASPNETCORE_HTTP_PORTS"]?.Split(',')[0])
            ?? 8080;

        _registrationId = $"{serviceName}-{address}-{port}";

        var registration = new
        {
            ID = _registrationId,
            Name = serviceName,
            Address = address,
            Port = port,
            Check = new
            {
                HTTP = $"http://{address}:{port}{settings.HealthCheckPath}",
                Interval = "10s",
                Timeout = "3s",
                DeregisterCriticalServiceAfter = "1m",
            },
        };

        try
        {
            using var client = httpClientFactory.CreateClient("consul");
            var url = $"{settings.Address.TrimEnd('/')}/v1/agent/service/register";
            using var content = new StringContent(
                JsonSerializer.Serialize(registration),
                Encoding.UTF8,
                "application/json");
            using var response = await client.PutAsync(url, content, cancellationToken);
            response.EnsureSuccessStatusCode();
            LogRegistered(logger, serviceName, _registrationId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // A discovery outage must not stop the service. It can still work without Consul.
            LogRegistrationFailed(logger, serviceName, exception);
            _registrationId = null;
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_registrationId is null)
        {
            return;
        }

        try
        {
            using var client = httpClientFactory.CreateClient("consul");
            var url = $"{options.Value.Address.TrimEnd('/')}/v1/agent/service/deregister/{_registrationId}";
            using var response = await client.PutAsync(url, content: null, cancellationToken);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogDeregistrationFailed(logger, serviceName, exception);
        }
    }

    private static int? ParsePort(string? value) =>
        int.TryParse(value, out var port) && port > 0 ? port : null;

    [LoggerMessage(Level = LogLevel.Information, Message = "Service {ServiceName} registered in Consul as {RegistrationId}.")]
    private static partial void LogRegistered(ILogger logger, string serviceName, string registrationId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Service {ServiceName} could not register in Consul. The service keeps running.")]
    private static partial void LogRegistrationFailed(ILogger logger, string serviceName, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Service {ServiceName} could not deregister from Consul.")]
    private static partial void LogDeregistrationFailed(ILogger logger, string serviceName, Exception exception);
}
