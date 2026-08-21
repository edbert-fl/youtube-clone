using FluentAssertions;
using YouTubeClone.Application.Videos;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Domain.Enums;

namespace YouTubeClone.UnitTests;

public class VideoAccessPolicyTests
{
    private static Video ReadyVideo(VideoVisibility visibility) =>
        new()
        {
            ChannelId = Guid.NewGuid(),
            Title = "Title",
            Visibility = visibility,
            Status = VideoStatus.Ready
        };

    [Theory]
    [InlineData(VideoVisibility.Public, true)]
    [InlineData(VideoVisibility.Unlisted, true)]
    [InlineData(VideoVisibility.Private, false)]
    public void AnonymousViewer_CanWatchReadyVideos_BasedOnVisibility(VideoVisibility visibility, bool expected)
    {
        VideoAccessPolicy.CanView(ReadyVideo(visibility), viewerChannelId: null).Should().Be(expected);
    }

    [Fact]
    public void Owner_CanWatchPrivateProcessingVideo()
    {
        var channelId = Guid.NewGuid();
        var video = ReadyVideo(VideoVisibility.Private);
        video.ChannelId = channelId;
        video.Status = VideoStatus.Processing;

        VideoAccessPolicy.CanView(video, channelId).Should().BeTrue();
    }

    [Fact]
    public void OtherUser_CannotWatchPrivateReadyVideo()
    {
        var video = ReadyVideo(VideoVisibility.Private);
        VideoAccessPolicy.CanView(video, Guid.NewGuid()).Should().BeFalse();
    }

    [Fact]
    public void DeletedVideo_IsHiddenFromEveryone()
    {
        var video = ReadyVideo(VideoVisibility.Public);
        video.SoftDelete();

        VideoAccessPolicy.CanView(video, video.ChannelId).Should().BeFalse();
        VideoAccessPolicy.AppearsInPublicFeed(video).Should().BeFalse();
    }

    [Fact]
    public void PublicFeed_IncludesOnlyPublicReadyVideos()
    {
        var video = ReadyVideo(VideoVisibility.Public);
        VideoAccessPolicy.AppearsInPublicFeed(video).Should().BeTrue();

        video.Visibility = VideoVisibility.Unlisted;
        VideoAccessPolicy.AppearsInPublicFeed(video).Should().BeFalse();
    }
}
