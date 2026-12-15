using System.Net;
using System.Text;
using System.Text.Json;
using BuildingBlocks.Contracts;
using BuildingBlocks.Search;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Reservation.Infrastructure.Search;

namespace BuildingBlocks.UnitTests;

public sealed class ElasticsearchReservationSearchIndexTests
{
    private static readonly ReservationSearchDocument Sample = new(
        Guid.Parse("11111111-1111-1111-1111-111111111111"),
        Guid.Parse("22222222-2222-2222-2222-222222222222"),
        "RES-100",
        "guest@example.com",
        "Pending",
        120.50m,
        "USD");

    private static ElasticsearchReservationSearchIndex CreateIndex(StubHandler handler) =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("http://localhost:9200/") },
            Options.Create(new SearchOptions { Enabled = true, Url = "http://localhost:9200", Index = "reservations" }),
            NullLogger<ElasticsearchReservationSearchIndex>.Instance);

    [Fact]
    public async Task Given_a_reservation_When_indexed_Then_the_index_is_created_once_and_the_document_is_put_with_refresh()
    {
        var handler = new StubHandler(HttpStatusCode.Created, "{\"result\":\"created\"}");
        var index = CreateIndex(handler);

        await index.IndexAsync(Sample, CancellationToken.None);
        await index.IndexAsync(Sample with { Status = "Confirmed" }, CancellationToken.None);

        Assert.Equal(3, handler.Requests.Count);
        Assert.Equal(HttpMethod.Put, handler.Requests[0].Method);
        Assert.Equal("/reservations", handler.Requests[0].Uri!.AbsolutePath);
        Assert.Contains("\"tenantId\":{\"type\":\"keyword\"}", handler.Requests[0].Body, StringComparison.Ordinal);
        Assert.Equal($"/reservations/_doc/{Sample.Id}?refresh=true", handler.Requests[1].Uri!.PathAndQuery);
        Assert.Contains("\"code\":\"RES-100\"", handler.Requests[1].Body, StringComparison.Ordinal);
        Assert.Contains("\"tenantId\":\"22222222-2222-2222-2222-222222222222\"", handler.Requests[1].Body, StringComparison.Ordinal);
        Assert.Equal($"/reservations/_doc/{Sample.Id}?refresh=true", handler.Requests[2].Uri!.PathAndQuery);
        Assert.Contains("\"status\":\"Confirmed\"", handler.Requests[2].Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Given_the_index_is_down_When_a_reservation_is_indexed_Then_the_caller_does_not_fail()
    {
        var handler = new StubHandler(HttpStatusCode.InternalServerError, "{\"error\":\"down\"}");
        var index = CreateIndex(handler);

        await index.IndexAsync(Sample, CancellationToken.None);
    }

    [Fact]
    public async Task Given_a_network_error_When_a_reservation_is_indexed_Then_the_caller_does_not_fail()
    {
        var index = CreateIndex(new StubHandler(new HttpRequestException("connection refused")));

        await index.IndexAsync(Sample, CancellationToken.None);
    }

    [Fact]
    public async Task Given_a_tenant_and_text_When_searching_Then_the_query_filters_by_tenant_and_searches_code_and_email()
    {
        var hits = JsonSerializer.Serialize(new
        {
            hits = new
            {
                hits = new[]
                {
                    new
                    {
                        _source = new
                        {
                            id = Sample.Id,
                            tenantId = Sample.TenantId,
                            code = Sample.Code,
                            customerEmail = Sample.CustomerEmail,
                            status = Sample.Status,
                            totalAmount = Sample.TotalAmount,
                            currency = Sample.Currency,
                        },
                    },
                },
            },
        });
        var handler = new StubHandler(HttpStatusCode.OK, hits);
        var index = CreateIndex(handler);

        var results = await index.SearchAsync(Sample.TenantId, "RES-100", CancellationToken.None);

        Assert.Equal(HttpMethod.Post, handler.LastRequest!.Method);
        Assert.Equal("/reservations/_search", handler.LastRequest.Uri!.AbsolutePath);
        using var body = JsonDocument.Parse(handler.LastRequest.Body);
        var boolean = body.RootElement.GetProperty("query").GetProperty("bool");
        Assert.Equal(Sample.TenantId, boolean.GetProperty("filter")[0].GetProperty("term").GetProperty("tenantId").GetGuid());
        var multiMatch = boolean.GetProperty("must")[0].GetProperty("multi_match");
        Assert.Equal("RES-100", multiMatch.GetProperty("query").GetString());
        Assert.Equal("code^3", multiMatch.GetProperty("fields")[0].GetString());

        var result = Assert.Single(results);
        Assert.Equal(Sample, result);
    }

    [Fact]
    public async Task Given_no_text_When_searching_Then_the_query_matches_all_inside_the_tenant_filter()
    {
        var handler = new StubHandler(HttpStatusCode.OK, "{\"hits\":{\"hits\":[]}}");
        var index = CreateIndex(handler);

        var results = await index.SearchAsync(Sample.TenantId, null, CancellationToken.None);

        Assert.Empty(results);
        using var body = JsonDocument.Parse(handler.LastRequest!.Body);
        Assert.True(body.RootElement.GetProperty("query").GetProperty("bool").GetProperty("must")[0].TryGetProperty("match_all", out _));
    }

    private sealed record RecordedRequest(HttpMethod Method, Uri Uri, string Body);

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode? _status;
        private readonly string _responseBody = string.Empty;
        private readonly Exception? _exception;

        public StubHandler(HttpStatusCode status, string responseBody)
        {
            _status = status;
            _responseBody = responseBody;
        }

        public StubHandler(Exception exception) => _exception = exception;

        public List<RecordedRequest> Requests { get; } = [];

        public RecordedRequest? LastRequest => Requests.Count == 0 ? null : Requests[^1];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            Requests.Add(new RecordedRequest(request.Method, request.RequestUri!, body));

            if (_exception is not null)
            {
                throw _exception;
            }

            // Creating the index answers 200; every other request uses the configured answer.
            if (request.Method == HttpMethod.Put && request.RequestUri!.AbsolutePath == "/reservations")
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"acknowledged\":true}", Encoding.UTF8, "application/json"),
                };
            }

            return new HttpResponseMessage(_status!.Value)
            {
                Content = new StringContent(_responseBody, Encoding.UTF8, "application/json"),
            };
        }
    }
}
