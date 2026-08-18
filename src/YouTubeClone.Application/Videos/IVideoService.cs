using YouTubeClone.Application.Videos;

namespace YouTubeClone.Application.Videos;

public interface IVideoService
{
    Task<CreateVideoResponse> CreateUploadSessionAsync(
        Guid userId,
        CreateVideoRequest request,
        CancellationToken cancellationToken = default);

    Task<VideoDetailDto> CompleteUploadAsync(
        Guid userId,
        Guid videoId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VideoSummaryDto>> ListMyVideosAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<VideoDetailDto> GetVideoAsync(
        Guid userId,
        Guid videoId,
        CancellationToken cancellationToken = default);

    Task<VideoDetailDto> UpdateVideoAsync(
        Guid userId,
        Guid videoId,
        UpdateVideoRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid userId,
        Guid videoId,
        CancellationToken cancellationToken = default);
}
