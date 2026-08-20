using FluentAssertions;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Domain.Enums;

namespace YouTubeClone.UnitTests;

public class VideoStateTests
{
    [Fact]
    public void MarkUploaded_WhenAlreadyUploaded_IsIdempotent()
    {
        var video = Video.Create(Guid.NewGuid(), "Title", null, VideoVisibility.Private);
        video.AssignOriginalKey("uploads/u/v/original.mp4");
        video.MarkUploaded();

        var act = () => video.MarkUploaded();

        act.Should().NotThrow();
        video.Status.Should().Be(VideoStatus.Uploaded);
    }

    [Fact]
    public void MarkUploaded_WithoutKey_Throws()
    {
        var video = Video.Create(Guid.NewGuid(), "Title", null, VideoVisibility.Private);

        var act = () => video.MarkUploaded();

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void AssignOriginalKey_WhenReady_Throws()
    {
        var video = Video.Create(Guid.NewGuid(), "Title", null, VideoVisibility.Private);
        video.AssignOriginalKey("uploads/u/v/original.mp4");
        video.MarkUploaded();
        video.Status = VideoStatus.Ready;

        var act = () => video.AssignOriginalKey("uploads/u/v/other.mp4");

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void SoftDelete_HidesIncompleteUpload()
    {
        var video = Video.Create(Guid.NewGuid(), "Title", null, VideoVisibility.Private);
        video.AssignOriginalKey("uploads/u/v/original.mp4");

        video.SoftDelete();

        video.IsDeleted.Should().BeTrue();
        video.Status.Should().Be(VideoStatus.Uploading);
    }

    [Fact]
    public void MarkProcessing_FromUploaded_SetsProcessing()
    {
        var video = UploadedVideo();

        video.MarkProcessing();

        video.Status.Should().Be(VideoStatus.Processing);
    }

    [Fact]
    public void MarkProcessing_FromUploading_Throws()
    {
        var video = Video.Create(Guid.NewGuid(), "Title", null, VideoVisibility.Private);

        var act = () => video.MarkProcessing();

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void MarkReady_FromProcessing_SetsDimensions()
    {
        var video = UploadedVideo();
        video.MarkProcessing();

        video.MarkReady(12, 1280, 720);

        video.Status.Should().Be(VideoStatus.Ready);
        video.DurationSeconds.Should().Be(12);
        video.Width.Should().Be(1280);
        video.Height.Should().Be(720);
    }

    [Fact]
    public void MarkFailed_FromProcessing_SetsReason()
    {
        var video = UploadedVideo();
        video.MarkProcessing();

        video.MarkFailed("ffprobe failed");

        video.Status.Should().Be(VideoStatus.Failed);
        video.FailureReason.Should().Be("ffprobe failed");
    }

    [Fact]
    public void MarkFailed_WhenReady_Throws()
    {
        var video = UploadedVideo();
        video.MarkProcessing();
        video.MarkReady(1, 640, 360);

        var act = () => video.MarkFailed("nope");

        act.Should().Throw<InvalidOperationException>();
    }

    private static Video UploadedVideo()
    {
        var video = Video.Create(Guid.NewGuid(), "Title", null, VideoVisibility.Private);
        video.AssignOriginalKey("uploads/u/v/original.mp4");
        video.MarkUploaded();
        return video;
    }
}
