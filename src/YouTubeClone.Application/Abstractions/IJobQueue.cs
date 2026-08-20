namespace YouTubeClone.Application.Abstractions;

public interface IJobQueue
{
    Task EnqueueTranscodeAsync(TranscodeJobMessage message, CancellationToken cancellationToken = default);

    Task<ReceivedTranscodeJob?> ReceiveTranscodeAsync(CancellationToken cancellationToken = default);

    Task DeleteAsync(string receiptHandle, CancellationToken cancellationToken = default);
}

public sealed record TranscodeJobMessage(
    Guid VideoId,
    string OriginalS3Key,
    DateTimeOffset RequestedAt);

public sealed record ReceivedTranscodeJob(
    TranscodeJobMessage Message,
    string ReceiptHandle,
    int ReceiveCount);
