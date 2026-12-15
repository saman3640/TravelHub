using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;

namespace BuildingBlocks.Storage;

/// <summary>
/// MinIO (S3 compatible) storage for visa documents. The bucket is private; upload and
/// download both go through this service, and the client only gets a presigned URL
/// that expires after <see cref="StorageOptions.PresignExpirySeconds"/>.
/// </summary>
public sealed class MinioDocumentStorage : IDocumentStorage, IDisposable
{
    private readonly StorageOptions _options;
    private readonly IMinioClient _client;
    private readonly SemaphoreSlim _bucketGate = new(1, 1);
    private volatile bool _bucketReady;

    public MinioDocumentStorage(IOptions<StorageOptions> options)
    {
        _options = options.Value;

        // Region is set here so presigning is local and does not need a bucket lookup call.
        _client = new MinioClient()
            .WithEndpoint(_options.Endpoint)
            .WithCredentials(_options.AccessKey, _options.SecretKey)
            .WithRegion(_options.Region)
            .WithSSL(_options.UseSsl)
            .Build();
    }

    public async Task<DocumentUrl> UploadAsync(
        Guid tenantId,
        Guid reservationId,
        Guid documentId,
        string contentType,
        Stream content,
        long length,
        CancellationToken cancellationToken)
    {
        DocumentRules.Validate(contentType, length, _options.MaxFileBytes);
        await EnsureBucketAsync(cancellationToken);

        var key = DocumentRules.BuildKey(tenantId, reservationId, documentId);
        var normalizedType = contentType.Split(';')[0].Trim().ToLowerInvariant();

        await _client.PutObjectAsync(
            new PutObjectArgs()
                .WithBucket(_options.Bucket)
                .WithObject(key)
                .WithStreamData(content)
                .WithObjectSize(length)
                .WithContentType(normalizedType),
            cancellationToken);

        return await CreateDownloadUrlAsync(tenantId, reservationId, documentId, cancellationToken);
    }

    public async Task<DocumentUrl> CreateDownloadUrlAsync(
        Guid tenantId,
        Guid reservationId,
        Guid documentId,
        CancellationToken cancellationToken)
    {
        var key = DocumentRules.BuildKey(tenantId, reservationId, documentId);
        var url = await _client.PresignedGetObjectAsync(
            new PresignedGetObjectArgs()
                .WithBucket(_options.Bucket)
                .WithObject(key)
                .WithExpiry(_options.PresignExpirySeconds));

        return new DocumentUrl(key, url, _options.PresignExpirySeconds);
    }

    public void Dispose() => _bucketGate.Dispose();

    private async Task EnsureBucketAsync(CancellationToken cancellationToken)
    {
        if (_bucketReady)
        {
            return;
        }

        await _bucketGate.WaitAsync(cancellationToken);

        try
        {
            if (_bucketReady)
            {
                return;
            }

            var exists = await _client.BucketExistsAsync(
                new BucketExistsArgs().WithBucket(_options.Bucket),
                cancellationToken);

            if (!exists)
            {
                await _client.MakeBucketAsync(
                    new MakeBucketArgs().WithBucket(_options.Bucket).WithLocation(_options.Region),
                    cancellationToken);
            }

            _bucketReady = true;
        }
        finally
        {
            _bucketGate.Release();
        }
    }
}
