using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Storage;

public static class StorageServiceCollectionExtensions
{
    public static IServiceCollection AddTravelHubDocumentStorage(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.AddSingleton<IDocumentStorage, MinioDocumentStorage>();

        return services;
    }
}
