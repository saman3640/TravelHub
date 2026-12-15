using BuildingBlocks.Search;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Reservation.Application.Abstractions;

namespace Reservation.Infrastructure.Search;

public static class ReservationSearchExtensions
{
    /// <summary>
    /// Uses Elasticsearch when <c>Search:Enabled</c> is true; otherwise the no-op index
    /// from Application stays in place.
    /// </summary>
    public static IServiceCollection AddReservationSearch(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(SearchOptions.SectionName);
        var options = section.Get<SearchOptions>() ?? new SearchOptions();

        services.Configure<SearchOptions>(section);

        if (!options.Enabled)
        {
            return services;
        }

        services.AddHttpClient<IReservationSearchIndex, ElasticsearchReservationSearchIndex>(client =>
        {
            client.BaseAddress = new Uri(options.Url.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(5);
        });

        return services;
    }
}
