namespace BuildingBlocks.Storage;

/// <summary>Object key and a presigned URL with a short lifetime.</summary>
public sealed record DocumentUrl(string Key, string Url, int ExpiresInSeconds);

public interface IDocumentStorage
{
    Task<DocumentUrl> UploadAsync(
        Guid tenantId,
        Guid reservationId,
        Guid documentId,
        string contentType,
        Stream content,
        long length,
        CancellationToken cancellationToken);

    Task<DocumentUrl> CreateDownloadUrlAsync(
        Guid tenantId,
        Guid reservationId,
        Guid documentId,
        CancellationToken cancellationToken);
}
