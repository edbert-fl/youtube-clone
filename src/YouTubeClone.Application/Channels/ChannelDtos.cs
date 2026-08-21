using YouTubeClone.Application.Videos;

namespace YouTubeClone.Application.Channels;

public sealed record ChannelDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string? Description,
    IReadOnlyList<VideoSummaryDto> Videos);
