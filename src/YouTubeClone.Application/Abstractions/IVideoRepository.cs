using YouTubeClone.Domain.Entities;

namespace YouTubeClone.Application.Abstractions;

public interface IVideoRepository
{
    Task<Video?> GetByIdAsync(Guid videoId, CancellationToken cancellationToken = default);

    Task<Video?> GetByIdForChannelAsync(Guid videoId, Guid channelId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Video>> ListByChannelAsync(Guid channelId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Video>> ListPublicFeedAsync(string? search, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Video>> ListPublicByChannelAsync(Guid channelId, CancellationToken cancellationToken = default);

    Task AddAsync(Video video, CancellationToken cancellationToken = default);

    void ReplaceOutputs(Video video, IReadOnlyList<VideoRendition> renditions, VideoThumbnail thumbnail);
}
