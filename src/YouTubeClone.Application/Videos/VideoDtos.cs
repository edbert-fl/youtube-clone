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
    DateTimeOffset CreatedAt);

public sealed record VideoDetailDto(
    Guid Id,
    string Title,
    string? Description,
    VideoVisibility Visibility,
    VideoStatus Status,
    string? OriginalS3Key,
    DateTimeOffset CreatedAt);
