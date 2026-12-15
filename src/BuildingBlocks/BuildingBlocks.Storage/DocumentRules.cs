using BuildingBlocks.Domain.Exceptions;

namespace BuildingBlocks.Storage;

/// <summary>
/// Rules for visa documents: allowed types, size limit and the object key shape.
/// The key starts with the tenant and the reservation, so two tenants never share a prefix.
/// </summary>
public static class DocumentRules
{
    private static readonly string[] AllowedContentTypes = ["application/pdf", "image/jpeg", "image/png"];

    public static readonly long DefaultMaxBytes = 5 * 1024 * 1024;

    public static void Validate(string? contentType, long length, long maxBytes = 0)
    {
        var limit = maxBytes > 0 ? maxBytes : DefaultMaxBytes;
        var normalized = contentType?.Split(';')[0].Trim().ToLowerInvariant();

        if (normalized is null || !AllowedContentTypes.Contains(normalized, StringComparer.Ordinal))
        {
            throw DomainException.Create(
                "document.type_not_allowed",
                "Only PDF, JPEG and PNG files are accepted.");
        }

        if (length <= 0)
        {
            throw DomainException.Create("document.empty", "The file is empty.");
        }

        if (length > limit)
        {
            throw DomainException.Create("document.too_large", $"The file is larger than {limit} bytes.");
        }
    }

    public static string BuildKey(Guid tenantId, Guid reservationId, Guid documentId) =>
        $"tenant/{tenantId}/reservation/{reservationId}/{documentId}";
}
