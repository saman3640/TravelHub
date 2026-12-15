using System.Net;
using System.Net.Http.Headers;
using BuildingBlocks.Security;
using BuildingBlocks.Storage;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Reservation.Api;

namespace TravelHub.Api.IntegrationTests;

/// <summary>
/// A stand-in for MinIO that keeps the real upload and download validation in the API.
/// </summary>
public sealed class FakeDocumentStorage : IDocumentStorage
{
    public string? LastContentType { get; private set; }

    public long LastLength { get; private set; }

    public Task<DocumentUrl> UploadAsync(
        Guid tenantId,
        Guid reservationId,
        Guid documentId,
        string contentType,
        Stream content,
        long length,
        CancellationToken cancellationToken)
    {
        LastContentType = contentType;
        LastLength = length;
        var key = DocumentRules.BuildKey(tenantId, reservationId, documentId);
        return Task.FromResult(new DocumentUrl(key, $"https://storage.test/{key}?X-Amz-Expires=300&X-Amz-Signature=fake", 300));
    }

    public Task<DocumentUrl> CreateDownloadUrlAsync(
        Guid tenantId,
        Guid reservationId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var key = DocumentRules.BuildKey(tenantId, reservationId, documentId);
        return Task.FromResult(new DocumentUrl(key, $"https://storage.test/{key}?X-Amz-Expires=300&X-Amz-Signature=fake", 300));
    }
}

public sealed class ReservationDocumentsApiFactory(string connectionString) : WebApplicationFactory<ReservationApiEntryPoint>
{
    public FakeDocumentStorage Storage { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Reservation", connectionString);
        builder.UseSetting("Messaging:Transport", "InMemory");
        builder.UseSetting("Storage:Enabled", "true");
        builder.ConfigureTestServices(services =>
        {
            services.UseTestAuthentication();
            services.RemoveAll<IDocumentStorage>();
            services.AddSingleton<IDocumentStorage>(Storage);
        });
    }
}

[Collection(PostgresTestGroup.Name)]
public sealed class ReservationDocumentsTests : ApiTestBase, IDisposable
{
    private readonly ReservationDocumentsApiFactory _factory;

    public ReservationDocumentsTests(PostgresFixture postgres) =>
        _factory = new ReservationDocumentsApiFactory(postgres.ConnectionString);

    private HttpClient Client => _factory.CreateClient();

    public void Dispose() => _factory.Dispose();

    [PostgresFact]
    public async Task Given_a_pdf_When_uploaded_for_a_reservation_Then_it_returns_201_with_a_key_under_the_tenant()
    {
        var tenantId = Guid.NewGuid();
        var reservationId = await CreateReservation(tenantId, "DOC-01");

        var response = await Upload(reservationId, tenantId, "%PDF-1.4 test", "application/pdf", "passport.pdf");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadJson(response);
        var key = body.GetProperty("key").GetString();
        Assert.NotNull(key);
        Assert.StartsWith($"tenant/{tenantId}/reservation/{reservationId}/", key, StringComparison.Ordinal);
        Assert.Equal(300, body.GetProperty("expiresInSeconds").GetInt32());
        Assert.StartsWith("https://storage.test/", body.GetProperty("url").GetString(), StringComparison.Ordinal);
        Assert.Equal("application/pdf", _factory.Storage.LastContentType);
    }

    [PostgresFact]
    public async Task Given_an_exe_When_uploaded_Then_it_returns_400_with_the_document_code()
    {
        var tenantId = Guid.NewGuid();
        var reservationId = await CreateReservation(tenantId, "DOC-02");

        var response = await Upload(reservationId, tenantId, "MZ", "application/x-msdownload", "virus.exe");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("document.type_not_allowed", body.GetProperty("code").GetString());
        Assert.Null(_factory.Storage.LastContentType);
    }

    [PostgresFact]
    public async Task Given_a_tenant_user_When_it_asks_for_a_document_of_another_tenant_Then_it_returns_404()
    {
        var ownerTenant = Guid.NewGuid();
        var reservationId = await CreateReservation(ownerTenant, "DOC-03");
        var documentId = Guid.NewGuid();

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/reservations/{reservationId}/documents/{documentId}");
        request.WithIdentity(Guid.NewGuid(), Permissions.ReservationRead);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal("reservation.not_found", body.GetProperty("code").GetString());
    }

    [PostgresFact]
    public async Task Given_the_owner_When_it_asks_for_a_download_url_Then_it_returns_a_presigned_url()
    {
        var tenantId = Guid.NewGuid();
        var reservationId = await CreateReservation(tenantId, "DOC-04");
        var documentId = Guid.NewGuid();

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/reservations/{reservationId}/documents/{documentId}");
        request.WithIdentity(tenantId, Permissions.ReservationRead);

        var response = await Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadJson(response);
        Assert.Equal(documentId, body.GetProperty("id").GetGuid());
        Assert.Contains("X-Amz-Signature=", body.GetProperty("url").GetString(), StringComparison.Ordinal);
    }

    private async Task<HttpResponseMessage> Upload(
        Guid reservationId,
        Guid tenantId,
        string content,
        string contentType,
        string fileName)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(System.Text.Encoding.UTF8.GetBytes(content));
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/reservations/{reservationId}/documents")
        {
            Content = form,
        };
        request.WithIdentity(tenantId, Permissions.ReservationRead, Permissions.ReservationCreate);

        return await Client.SendAsync(request);
    }

    private async Task<Guid> CreateReservation(Guid tenantId, string code)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/reservations")
        {
            Content = Json(new
            {
                tenantId,
                code,
                customerEmail = "guest@example.com",
                items = new object[]
                {
                    new
                    {
                        description = "Flight",
                        start = "2026-05-01T08:00:00Z",
                        end = "2026-05-01T10:00:00Z",
                        amount = 99.99m,
                        currency = "USD",
                    },
                },
            }),
        };
        request.WithIdentity(tenantId: null);

        var response = await Client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await ReadJson(response);
        return body.GetProperty("id").GetGuid();
    }
}
