using System.Security.Claims;
using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Security;
using BuildingBlocks.Storage;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using Reservation.Application.Queries;

namespace Reservation.Api.Documents;

public sealed record DocumentResponse(Guid Id, string Key, string Url, int ExpiresInSeconds);

/// <summary>
/// Visa documents of one reservation. The file is first checked for type and size, then
/// the caller must see the reservation (tenant isolation answers 404 otherwise). The
/// bucket is private; every answer carries a presigned URL with a short expiry.
/// </summary>
public static class DocumentEndpoints
{
    public static IEndpointRouteBuilder MapReservationDocumentEndpoints(this IEndpointRouteBuilder app)
    {
        var documents = app.MapGroup("/api/reservations/{reservationId:guid}/documents")
            .WithTags("ReservationDocuments")
            .RequireAuthorization(Permissions.ReservationRead);

        documents.MapPost("/", Upload)
            .RequireAuthorization(Permissions.ReservationCreate)
            .DisableAntiforgery()
            .WithName("UploadReservationDocument");

        documents.MapGet("/{documentId:guid}", Download)
            .WithName("GetReservationDocumentUrl");

        return app;
    }

    private static async Task<IResult> Upload(
        Guid reservationId,
        IFormFile file,
        ClaimsPrincipal user,
        ISender sender,
        IDocumentStorage storage,
        IOptions<StorageOptions> options,
        CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled)
        {
            return StorageDisabled();
        }

        var reservation = await sender.SendAsync(
            new GetReservationQuery(reservationId, user.Resolve(null)),
            cancellationToken);

        DocumentRules.Validate(file.ContentType, file.Length, options.Value.MaxFileBytes);

        var documentId = Guid.NewGuid();
        await using var stream = file.OpenReadStream();
        var result = await storage.UploadAsync(
            reservation.TenantId,
            reservationId,
            documentId,
            file.ContentType,
            stream,
            file.Length,
            cancellationToken);

        return TypedResults.Created(
            $"/api/reservations/{reservationId}/documents/{documentId}",
            new DocumentResponse(documentId, result.Key, result.Url, result.ExpiresInSeconds));
    }

    private static async Task<IResult> Download(
        Guid reservationId,
        Guid documentId,
        ClaimsPrincipal user,
        ISender sender,
        IDocumentStorage storage,
        IOptions<StorageOptions> options,
        CancellationToken cancellationToken)
    {
        if (!options.Value.Enabled)
        {
            return StorageDisabled();
        }

        var reservation = await sender.SendAsync(
            new GetReservationQuery(reservationId, user.Resolve(null)),
            cancellationToken);

        var result = await storage.CreateDownloadUrlAsync(
            reservation.TenantId,
            reservationId,
            documentId,
            cancellationToken);

        return TypedResults.Ok(new DocumentResponse(documentId, result.Key, result.Url, result.ExpiresInSeconds));
    }

    private static ProblemHttpResult StorageDisabled() =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            extensions: new Dictionary<string, object?> { ["code"] = "storage.disabled" });
}
