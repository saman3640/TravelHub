namespace BuildingBlocks.Storage;

/// <summary>
/// Object storage settings. Files stay private in the bucket; a client reads one only
/// through a short-lived presigned URL.
/// </summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public bool Enabled { get; set; }

    public string Endpoint { get; set; } = "localhost:9000";

    public bool UseSsl { get; set; }

    public string AccessKey { get; set; } = "travelhub";

    public string SecretKey { get; set; } = "travelhub-secret";

    public string Region { get; set; } = "us-east-1";

    public string Bucket { get; set; } = "visa-documents";

    public int PresignExpirySeconds { get; set; } = 300;

    public long MaxFileBytes { get; set; } = 5 * 1024 * 1024;
}
