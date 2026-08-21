using YouTubeClone.Domain.Entities;
using YouTubeClone.Domain.Enums;

namespace YouTubeClone.Application.Videos;

public static class VideoAccessPolicy
{
    public static bool CanView(Video video, Guid? viewerChannelId)
    {
        if (video.IsDeleted)
        {
            return false;
        }

        if (viewerChannelId.HasValue && video.ChannelId == viewerChannelId.Value)
        {
            return true;
        }

        if (video.Status != VideoStatus.Ready)
        {
            return false;
        }

        return video.Visibility is VideoVisibility.Public or VideoVisibility.Unlisted;
    }

    public static bool AppearsInPublicFeed(Video video) =>
        !video.IsDeleted
        && video.Status == VideoStatus.Ready
        && video.Visibility == VideoVisibility.Public;
}
