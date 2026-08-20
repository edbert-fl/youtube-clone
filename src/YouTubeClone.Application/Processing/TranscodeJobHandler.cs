using YouTubeClone.Application.Abstractions;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Domain.Enums;

namespace YouTubeClone.Application.Processing;

public interface ITranscodeJobHandler
{
    Task HandleAsync(ReceivedTranscodeJob job, CancellationToken cancellationToken = default);
}

public sealed class TranscodeJobHandler(
    IVideoRepository videos,
    IObjectStorage objectStorage,
    IVideoProcessor processor,
    IUnitOfWork unitOfWork) : ITranscodeJobHandler
{
    public const int MaxReceiveCount = 3;

    public async Task HandleAsync(ReceivedTranscodeJob job, CancellationToken cancellationToken = default)
    {
        var video = await videos.GetByIdAsync(job.Message.VideoId, cancellationToken);
        if (video is null || video.IsDeleted)
        {
            return;
        }

        if (video.Status is VideoStatus.Ready)
        {
            return;
        }

        if (video.Status is VideoStatus.Failed)
        {
            return;
        }

        try
        {
            video.MarkProcessing();
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var workDir = Path.Combine(Path.GetTempPath(), "ytc-transcode", video.Id.ToString("N"));
            Directory.CreateDirectory(workDir);

            try
            {
                var extension = Path.GetExtension(job.Message.OriginalS3Key);
                if (string.IsNullOrWhiteSpace(extension))
                {
                    extension = ".mp4";
                }

                var inputPath = Path.Combine(workDir, $"original{extension}");
                await objectStorage.DownloadToFileAsync(job.Message.OriginalS3Key, inputPath, cancellationToken);

                var outputs = await processor.TranscodeAsync(inputPath, workDir, video.Id, cancellationToken);

                await objectStorage.UploadFileAsync(outputs.Hq.ObjectKey, outputs.Hq.LocalPath, "video/mp4", cancellationToken);
                await objectStorage.UploadFileAsync(outputs.Lq.ObjectKey, outputs.Lq.LocalPath, "video/mp4", cancellationToken);
                await objectStorage.UploadFileAsync(outputs.Thumbnail.ObjectKey, outputs.Thumbnail.LocalPath, "image/jpeg", cancellationToken);

                videos.ReplaceOutputs(
                    video,
                    [
                        new VideoRendition
                        {
                            VideoId = video.Id,
                            Quality = RenditionQuality.Hq,
                            S3Key = outputs.Hq.ObjectKey,
                            Width = outputs.Hq.Width,
                            Height = outputs.Hq.Height,
                            Bitrate = outputs.Hq.BitrateKbps,
                            SizeBytes = outputs.Hq.SizeBytes
                        },
                        new VideoRendition
                        {
                            VideoId = video.Id,
                            Quality = RenditionQuality.Lq,
                            S3Key = outputs.Lq.ObjectKey,
                            Width = outputs.Lq.Width,
                            Height = outputs.Lq.Height,
                            Bitrate = outputs.Lq.BitrateKbps,
                            SizeBytes = outputs.Lq.SizeBytes
                        }
                    ],
                    new VideoThumbnail
                    {
                        VideoId = video.Id,
                        S3Key = outputs.Thumbnail.ObjectKey,
                        Width = outputs.Thumbnail.Width,
                        Height = outputs.Thumbnail.Height
                    });

                video.MarkReady(outputs.DurationSeconds, outputs.SourceWidth, outputs.SourceHeight);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                TryDeleteDirectory(workDir);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException && job.ReceiveCount >= MaxReceiveCount)
        {
            video.MarkFailed(ex.Message);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw;
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch
        {
            // Temp cleanup is best-effort.
        }
    }
}
