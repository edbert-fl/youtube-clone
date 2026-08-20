namespace YouTubeClone.Application.Processing;

public interface IVideoProcessor
{
    Task<TranscodeOutputs> TranscodeAsync(
        string inputPath,
        string outputDirectory,
        Guid videoId,
        CancellationToken cancellationToken = default);
}

public sealed record TranscodeOutputs(
    int DurationSeconds,
    int SourceWidth,
    int SourceHeight,
    RenditionOutput Hq,
    RenditionOutput Lq,
    ThumbnailOutput Thumbnail);

public sealed record RenditionOutput(
    string LocalPath,
    string ObjectKey,
    int Width,
    int Height,
    int BitrateKbps,
    long SizeBytes);

public sealed record ThumbnailOutput(
    string LocalPath,
    string ObjectKey,
    int Width,
    int Height);
