using FluentAssertions;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Domain.Enums;

namespace YouTubeClone.UnitTests;

public class VideoTests
{
    [Fact]
    public void Create_WithValidTitle_SetsUploadingStatus()
    {
        var channelId = Guid.NewGuid();

        var video = Video.Create(channelId, "  Hello World  ", "desc", VideoVisibility.Public);

        Assert.Equal(channelId, video.ChannelId);
        Assert.Equal("Hello World", video.Title);
        Assert.Equal("desc", video.Description);
        Assert.Equal(VideoVisibility.Public, video.Visibility);
        Assert.Equal(VideoStatus.Uploading, video.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithEmptyTitle_Throws(string? title)
    {
        Assert.Throws<ArgumentException>(() =>
            Video.Create(Guid.NewGuid(), title!, null, VideoVisibility.Private));
    }
}
