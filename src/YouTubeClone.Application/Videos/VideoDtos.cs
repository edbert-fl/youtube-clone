using YouTubeClone.Domain.Enums;

namespace YouTubeClone.Application.Videos;

public sealed record CreateVideoRequest(
    string Title,
    string? Description,
    VideoVisibility Visibility,
    string ContentType,
    string FileName);

public sealed record UpdateVideoRequest(
    string Title,
    string? Description,
    VideoVisibility Visibility);

public sealed record CreateVideoResponse(
    Guid VideoId,
    string UploadUrl,
    IReadOnlyDictionary<string, string> UploadHeaders,
    string OriginalS3Key);

public sealed record VideoSummaryDto(
    Guid Id,
    string Title,
    VideoVisibility Visibility,
    VideoStatus Status,
    DateTimeOffset CreatedAt,
    string? ThumbnailUrl = null,
    string? ChannelName = null,
    string? ChannelSlug = null);

public sealed record VideoDetailDto(
    Guid Id,
    string Title,
    string? Description,
    VideoVisibility Visibility,
    VideoStatus Status,
    string? OriginalS3Key,
    DateTimeOffset CreatedAt,
    int? DurationSeconds = null,
    int? Width = null,
    int? Height = null,
    string? ThumbnailUrl = null,
    string? FailureReason = null,
    IReadOnlyList<VideoRenditionDto>? Renditions = null,
    string? ChannelName = null,
    string? ChannelSlug = null,
    bool IsOwner = false);

public sealed record VideoRenditionDto(
    string Quality,
    string Url,
    int Width,
    int Height);
