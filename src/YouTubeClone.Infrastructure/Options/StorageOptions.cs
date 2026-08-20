namespace YouTubeClone.Infrastructure.Options;

public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public string Provider { get; set; } = "S3";

    public string BucketName { get; set; } = "ytc-media-local";

    public string Region { get; set; } = "us-east-1";

    public string? ServiceUrl { get; set; }

    /// <summary>
    /// Browser-facing S3/MinIO base URL used when signing upload/playback URLs.
    /// Inside Compose the API uses <see cref="ServiceUrl"/> (e.g. http://minio:9000).
    /// The browser must use a different host than the web app (e.g. http://127.0.0.1:9000)
    /// so localhost cookies are not sent to MinIO and rejected as 400.
    /// </summary>
    public string? PublicUrl { get; set; }

    public string AccessKey { get; set; } = "minioadmin";

    public string SecretKey { get; set; } = "minioadmin";

    public bool ForcePathStyle { get; set; } = true;
}
