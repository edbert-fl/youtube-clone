namespace YouTubeClone.Infrastructure.Options;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string Provider { get; set; } = "S3";

    public string BucketName { get; set; } = "ytc-media-local";

    public string Region { get; set; } = "us-east-1";

    public string? ServiceUrl { get; set; }

    /// <summary>
    /// Browser-facing S3/MinIO base URL used when signing upload URLs.
    /// Inside Compose the API uses <see cref="ServiceUrl"/> (e.g. http://minio:9000)
    /// but the browser must PUT to localhost (e.g. http://localhost:9000).
    /// </summary>
    public string? PublicUrl { get; set; }

    public string AccessKey { get; set; } = "minioadmin";

    public string SecretKey { get; set; } = "minioadmin";

    public bool ForcePathStyle { get; set; } = true;
}
