using System.Net.Http.Json;
using System.Text.Json;
using BuildingBlocks.Contracts;
using BuildingBlocks.Search;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Reservation.Application.Abstractions;

namespace Reservation.Infrastructure.Search;

/// <summary>
/// Elasticsearch over its HTTP API. Indexing and delete are best effort: a search
/// outage must not fail a reservation change that is already saved in PostgreSQL.
/// Search itself reads only the fields of <see cref="ReservationSearchDocument"/>.
/// </summary>
public sealed partial class ElasticsearchReservationSearchIndex(
    HttpClient httpClient,
    IOptions<SearchOptions> options,
    ILogger<ElasticsearchReservationSearchIndex> logger) : IReservationSearchIndex
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task IndexAsync(ReservationSearchDocument document, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.PutAsJsonAsync(
                IndexUrl($"/_doc/{document.Id}?refresh=true"),
                document,
                Json,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                LogIndexFailed(logger, document.Id, (int)response.StatusCode);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogIndexFailed(logger, document.Id, exception);
        }
    }

    public async Task DeleteAsync(Guid reservationId, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await httpClient.DeleteAsync(IndexUrl($"/_doc/{reservationId}?refresh=true"), cancellationToken);

            if (!response.IsSuccessStatusCode && response.StatusCode != System.Net.HttpStatusCode.NotFound)
            {
                LogDeleteFailed(logger, reservationId, (int)response.StatusCode);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogDeleteFailed(logger, reservationId, exception);
        }
    }

    public async Task<IReadOnlyList<ReservationSearchDocument>> SearchAsync(
        Guid? tenantId,
        string? query,
        CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(
            IndexUrl("/_search"),
            BuildQuery(tenantId, query),
            Json,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

        var results = new List<ReservationSearchDocument>();

        foreach (var hit in document.RootElement.GetProperty("hits").GetProperty("hits").EnumerateArray())
        {
            var source = hit.GetProperty("_source").Deserialize<ReservationSearchDocument>(Json);

            if (source is not null)
            {
                results.Add(source);
            }
        }

        return results;
    }

    internal static object BuildQuery(Guid? tenantId, string? query)
    {
        var filters = new List<object>();

        if (tenantId is not null)
        {
            filters.Add(new { term = new Dictionary<string, object> { ["tenantId"] = tenantId.Value } });
        }

        object textQuery = string.IsNullOrWhiteSpace(query)
            ? new { match_all = new { } }
            : new
            {
                multi_match = new
                {
                    query = query.Trim(),
                    fields = new[] { "code^3", "customerEmail" },
                },
            };

        return new
        {
            size = 20,
            query = new
            {
                @bool = new
                {
                    filter = filters,
                    must = new[] { textQuery },
                },
            },
        };
    }

    private string IndexUrl(string suffix) =>
        $"{options.Value.Url.TrimEnd('/')}/{options.Value.Index}{suffix}";

    [LoggerMessage(Level = LogLevel.Warning, Message = "Search index update failed for reservation {ReservationId} with status {StatusCode}.")]
    private static partial void LogIndexFailed(ILogger logger, Guid reservationId, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Search index update failed for reservation {ReservationId}.")]
    private static partial void LogIndexFailed(ILogger logger, Guid reservationId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Search index delete failed for reservation {ReservationId} with status {StatusCode}.")]
    private static partial void LogDeleteFailed(ILogger logger, Guid reservationId, int statusCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Search index delete failed for reservation {ReservationId}.")]
    private static partial void LogDeleteFailed(ILogger logger, Guid reservationId, Exception exception);
}
