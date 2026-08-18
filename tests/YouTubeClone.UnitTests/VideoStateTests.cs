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
}
