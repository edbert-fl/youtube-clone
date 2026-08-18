namespace YouTubeClone.Infrastructure.Options;

public sealed class QueueOptions
{
    public const string SectionName = "Queue";

    public string Provider { get; set; } = "SQS";

    public string TranscodeQueueUrl { get; set; } = "http://localhost:9324/queue/transcode-jobs";

    public string? ServiceUrl { get; set; }

    public string Region { get; set; } = "us-east-1";

    public string AccessKey { get; set; } = "x";

    public string SecretKey { get; set; } = "x";
}
