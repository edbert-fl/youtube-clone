namespace YouTubeClone.Application.Abstractions;

public interface IJobQueue
{
    Task EnqueueTranscodeAsync(TranscodeJobMessage message, CancellationToken cancellationToken = default);
}

public sealed record TranscodeJobMessage(
    Guid VideoId,
    string OriginalS3Key,
    DateTimeOffset RequestedAt);
