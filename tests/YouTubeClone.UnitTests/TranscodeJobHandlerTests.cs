using FluentAssertions;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Application.Processing;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Domain.Enums;

namespace YouTubeClone.UnitTests;

public class TranscodeJobHandlerTests
{
    [Fact]
    public async Task ReadyVideo_IsSkipped()
    {
        var video = UploadedVideo();
        video.MarkProcessing();
        video.MarkReady(1, 640, 360);
        var processor = new RecordingProcessor();
        var handler = CreateHandler(video, new MemoryStorage(), processor);

        await handler.HandleAsync(Job(video, receiveCount: 1));

        processor.Calls.Should().Be(0);
        video.Status.Should().Be(VideoStatus.Ready);
    }

    [Fact]
    public async Task SuccessfulTranscode_MarksReadyAndWritesOutputs()
    {
        var video = UploadedVideo();
        var storage = new MemoryStorage();
        storage.Objects[video.OriginalS3Key!] = [1, 2, 3];
        var handler = CreateHandler(video, storage, new RecordingProcessor());

        await handler.HandleAsync(Job(video, receiveCount: 1));

        video.Status.Should().Be(VideoStatus.Ready);
        video.DurationSeconds.Should().Be(9);
        video.Renditions.Should().HaveCount(2);
        video.Thumbnail.Should().NotBeNull();
        storage.Objects.Should().ContainKey(FfmpegArgBuilder.HqObjectKey(video.Id));
        storage.Objects.Should().ContainKey(FfmpegArgBuilder.LqObjectKey(video.Id));
        storage.Objects.Should().ContainKey(FfmpegArgBuilder.ThumbObjectKey(video.Id));
    }

    [Fact]
    public async Task LastReceive_MarksFailedAndRethrows()
    {
        var video = UploadedVideo();
        var storage = new MemoryStorage();
        var handler = CreateHandler(video, storage, new RecordingProcessor { Throw = true });

        var act = () => handler.HandleAsync(Job(video, receiveCount: TranscodeJobHandler.MaxReceiveCount));

        await act.Should().ThrowAsync<InvalidOperationException>();
        video.Status.Should().Be(VideoStatus.Failed);
        video.FailureReason.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task EarlyReceive_LeavesProcessingAndRethrows()
    {
        var video = UploadedVideo();
        var handler = CreateHandler(video, new MemoryStorage(), new RecordingProcessor { Throw = true });

        var act = () => handler.HandleAsync(Job(video, receiveCount: 1));

        await act.Should().ThrowAsync<InvalidOperationException>();
        video.Status.Should().Be(VideoStatus.Processing);
        video.FailureReason.Should().BeNull();
    }

    [Fact]
    public async Task DeletedVideo_IsSkipped()
    {
        var video = UploadedVideo();
        video.SoftDelete();
        var processor = new RecordingProcessor();
        var handler = CreateHandler(video, new MemoryStorage(), processor);

        await handler.HandleAsync(Job(video, receiveCount: 1));

        processor.Calls.Should().Be(0);
        video.Status.Should().Be(VideoStatus.Uploaded);
        video.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task FailedVideo_IsSkipped()
    {
        var video = UploadedVideo();
        video.MarkProcessing();
        video.MarkFailed("already failed");
        var processor = new RecordingProcessor();
        var handler = CreateHandler(video, new MemoryStorage(), processor);

        await handler.HandleAsync(Job(video, receiveCount: 1));

        processor.Calls.Should().Be(0);
        video.Status.Should().Be(VideoStatus.Failed);
    }

    [Fact]
    public async Task MissingOriginalObject_OnFinalRetry_MarksFailed()
    {
        var video = UploadedVideo();
        var handler = CreateHandler(video, new MemoryStorage(), new RecordingProcessor());

        var act = () => handler.HandleAsync(Job(video, receiveCount: TranscodeJobHandler.MaxReceiveCount));

        await act.Should().ThrowAsync<InvalidOperationException>();
        video.Status.Should().Be(VideoStatus.Failed);
    }

    [Fact]
    public async Task DuplicateDelivery_WhileProcessing_RunsTranscodeAgain()
    {
        var video = UploadedVideo();
        var storage = new MemoryStorage();
        storage.Objects[video.OriginalS3Key!] = [1, 2, 3];
        var processor = new RecordingProcessor();
        var handler = CreateHandler(video, storage, processor);

        await handler.HandleAsync(Job(video, receiveCount: 1));
        video.Status.Should().Be(VideoStatus.Ready);
        processor.Calls.Should().Be(1);

        video.Status = VideoStatus.Processing;
        await handler.HandleAsync(Job(video, receiveCount: 2));

        processor.Calls.Should().Be(2);
    }

    private static TranscodeJobHandler CreateHandler(Video video, MemoryStorage storage, RecordingProcessor processor) =>
        new(new FakeVideos(video), storage, processor, new FakeUnitOfWork());

    private static ReceivedTranscodeJob Job(Video video, int receiveCount) =>
        new(new TranscodeJobMessage(video.Id, video.OriginalS3Key!, DateTimeOffset.UtcNow), "receipt", receiveCount);

    private static Video UploadedVideo()
    {
        var video = Video.Create(Guid.NewGuid(), "Title", null, VideoVisibility.Private);
        video.AssignOriginalKey("uploads/u/v/original.mp4");
        video.MarkUploaded();
        return video;
    }

    private sealed class FakeVideos(Video video) : IVideoRepository
    {
        public Task<Video?> GetByIdAsync(Guid videoId, CancellationToken cancellationToken = default) =>
            Task.FromResult(videoId == video.Id ? video : null);

        public Task<Video?> GetByIdForChannelAsync(Guid videoId, Guid channelId, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<Video>> ListByChannelAsync(Guid channelId, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<Video>> ListPublicFeedAsync(string? search, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<Video>> ListPublicByChannelAsync(Guid channelId, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task AddAsync(Video videoToAdd, CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public void ReplaceOutputs(Video videoToUpdate, IReadOnlyList<VideoRendition> renditions, VideoThumbnail thumbnail) =>
            videoToUpdate.ReplaceOutputs(renditions, thumbnail);
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }

    private sealed class MemoryStorage : IObjectStorage
    {
        public Dictionary<string, byte[]> Objects { get; } = new();

        public Task<PresignedUpload> CreatePresignedPutAsync(
            string objectKey,
            string contentType,
            TimeSpan expiresIn,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<string> CreatePresignedGetAsync(
            string objectKey,
            TimeSpan expiresIn,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<bool> ObjectExistsAsync(string objectKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(Objects.ContainsKey(objectKey));

        public Task<long?> GetObjectSizeBytesAsync(string objectKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(Objects.TryGetValue(objectKey, out var bytes) ? (long?)bytes.Length : null);

        public async Task DownloadToFileAsync(string objectKey, string destinationPath, CancellationToken cancellationToken = default)
        {
            if (!Objects.TryGetValue(objectKey, out var bytes))
            {
                throw new InvalidOperationException($"Object '{objectKey}' was not found.");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            await File.WriteAllBytesAsync(destinationPath, bytes, cancellationToken);
        }

        public async Task UploadFileAsync(
            string objectKey,
            string sourcePath,
            string contentType,
            CancellationToken cancellationToken = default)
        {
            Objects[objectKey] = await File.ReadAllBytesAsync(sourcePath, cancellationToken);
        }

        public Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default)
        {
            Objects.Remove(objectKey);
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingProcessor : IVideoProcessor
    {
        public int Calls { get; private set; }
        public bool Throw { get; init; }

        public async Task<TranscodeOutputs> TranscodeAsync(
            string inputPath,
            string outputDirectory,
            Guid videoId,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            if (Throw)
            {
                throw new InvalidOperationException("ffmpeg failed");
            }

            var hqPath = Path.Combine(outputDirectory, "hq.mp4");
            var lqPath = Path.Combine(outputDirectory, "lq.mp4");
            var thumbPath = Path.Combine(outputDirectory, "thumb.jpg");
            await File.WriteAllTextAsync(hqPath, "hq", cancellationToken);
            await File.WriteAllTextAsync(lqPath, "lq", cancellationToken);
            await File.WriteAllTextAsync(thumbPath, "thumb", cancellationToken);

            return new TranscodeOutputs(
                9,
                1280,
                720,
                new RenditionOutput(hqPath, FfmpegArgBuilder.HqObjectKey(videoId), 1280, 720, 5000, 2),
                new RenditionOutput(lqPath, FfmpegArgBuilder.LqObjectKey(videoId), 854, 480, 1000, 2),
                new ThumbnailOutput(thumbPath, FfmpegArgBuilder.ThumbObjectKey(videoId), 1280, 720));
        }
    }
}
