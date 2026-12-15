using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.ServiceDiscovery;

public static class ServiceDiscoveryExtensions
{
    /// <summary>
    /// Adds Consul registration for this service. Registration is a no-op when
    /// <c>Consul:Enabled</c> is false, so tests and local runs need no Consul.
    /// </summary>
    public static IServiceCollection AddConsulRegistration(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName)
    {
        services.Configure<ConsulOptions>(configuration.GetSection(ConsulOptions.SectionName));
        services.AddHttpClient("consul");
        services.AddHostedService(provider => new ConsulServiceRegistration(
            serviceName,
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<ConsulOptions>>(),
            provider.GetRequiredService<IHttpClientFactory>(),
            configuration,
            provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<ConsulServiceRegistration>>()));

        return services;
    }
}
