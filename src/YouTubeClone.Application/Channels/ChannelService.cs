using YouTubeClone.Application.Abstractions;
using YouTubeClone.Application.Common;
using YouTubeClone.Application.Videos;
using YouTubeClone.Domain.Enums;

namespace YouTubeClone.Application.Channels;

public sealed class ChannelService(
    IUserRepository users,
    IVideoRepository videos,
    IObjectStorage objectStorage) : IChannelService
{
    public async Task<ChannelDetailDto> GetBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        var normalized = slug.Trim().ToLowerInvariant();
        var channel = await users.GetChannelBySlugAsync(normalized, cancellationToken)
            ?? throw new NotFoundException("Channel not found.");

        var items = await videos.ListPublicByChannelAsync(channel.Id, cancellationToken);
        var summaries = new List<VideoSummaryDto>(items.Count);
        foreach (var video in items)
        {
            summaries.Add(await MapSummaryAsync(video, channel.Name, channel.Slug, cancellationToken));
        }

        return new ChannelDetailDto(
            channel.Id,
            channel.Name,
            channel.Slug,
            channel.Description,
            summaries);
    }

    private async Task<VideoSummaryDto> MapSummaryAsync(
        Domain.Entities.Video video,
        string channelName,
        string channelSlug,
        CancellationToken cancellationToken)
    {
        string? thumbnailUrl = null;
        if (video.Thumbnail is not null)
        {
            thumbnailUrl = await objectStorage.CreatePresignedGetAsync(
                video.Thumbnail.S3Key,
                TimeSpan.FromHours(6),
                cancellationToken);
        }

        return new VideoSummaryDto(
            video.Id,
            video.Title,
            video.Visibility,
            video.Status,
            video.CreatedAt,
            thumbnailUrl,
            channelName,
            channelSlug);
    }
}
