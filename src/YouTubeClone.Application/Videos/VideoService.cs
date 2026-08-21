using YouTubeClone.Application.Abstractions;
using YouTubeClone.Application.Common;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Domain.Enums;

namespace YouTubeClone.Application.Videos;

public sealed class VideoService(
    IUserRepository users,
    IVideoRepository videos,
    IObjectStorage objectStorage,
    IJobQueue jobQueue,
    IUnitOfWork unitOfWork) : IVideoService
{
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "video/mp4",
        "video/webm",
        "video/quicktime"
    };

    private static readonly TimeSpan UploadUrlLifetime = TimeSpan.FromHours(1);
    private const long MaxUploadBytes = 100L * 1024 * 1024;

    public async Task<CreateVideoResponse> CreateUploadSessionAsync(
        Guid userId,
        CreateVideoRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateContentType(request.ContentType);
        ValidateFileName(request.FileName);

        var user = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        if (user.Channel is null)
        {
            throw new NotFoundException("Channel not found for user.");
        }

        var video = Video.Create(user.Channel.Id, request.Title, request.Description, request.Visibility);
        var extension = Path.GetExtension(request.FileName);
        var objectKey = $"uploads/{userId}/{video.Id}/original{extension}";
        video.AssignOriginalKey(objectKey);

        var presigned = await objectStorage.CreatePresignedPutAsync(
            objectKey,
            request.ContentType,
            UploadUrlLifetime,
            cancellationToken);

        await videos.AddAsync(video, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateVideoResponse(
            video.Id,
            presigned.Url,
            presigned.Headers,
            objectKey);
    }

    public async Task<VideoDetailDto> CompleteUploadAsync(
        Guid userId,
        Guid videoId,
        CancellationToken cancellationToken = default)
    {
        var channelId = await GetChannelIdForUserAsync(userId, cancellationToken);
        var video = await videos.GetByIdForChannelAsync(videoId, channelId, cancellationToken)
            ?? throw new NotFoundException("Video not found.");

        if (video.IsDeleted)
        {
            throw new NotFoundException("Video not found.");
        }

        if (video.Status == VideoStatus.Uploaded)
        {
            return await MapDetailAsync(video, isOwner: true, cancellationToken);
        }

        if (video.Status != VideoStatus.Uploading)
        {
            throw new ConflictException($"Video cannot be completed while status is {video.Status}.");
        }

        if (string.IsNullOrWhiteSpace(video.OriginalS3Key))
        {
            throw new ConflictException("Video has no upload key assigned.");
        }

        var exists = await objectStorage.ObjectExistsAsync(video.OriginalS3Key, cancellationToken);
        if (!exists)
        {
            throw new ValidationException("Uploaded object was not found in storage.");
        }

        var sizeBytes = await objectStorage.GetObjectSizeBytesAsync(video.OriginalS3Key, cancellationToken);
        if (sizeBytes is null or > MaxUploadBytes)
        {
            throw new ValidationException($"Upload exceeds the maximum size of {MaxUploadBytes / (1024 * 1024)} MB.");
        }

        video.MarkUploaded();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await jobQueue.EnqueueTranscodeAsync(
            new TranscodeJobMessage(video.Id, video.OriginalS3Key, DateTimeOffset.UtcNow),
            cancellationToken);

        return await MapDetailAsync(video, isOwner: true, cancellationToken);
    }

    public async Task<IReadOnlyList<VideoSummaryDto>> ListMyVideosAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var channelId = await GetChannelIdForUserAsync(userId, cancellationToken);
        var items = await videos.ListByChannelAsync(channelId, cancellationToken);

        var abandoned = items
            .Where(v => !v.IsDeleted && v.Status == VideoStatus.Uploading)
            .ToList();

        if (abandoned.Count > 0)
        {
            foreach (var video in abandoned)
            {
                await DeleteVideoObjectsAsync(video, cancellationToken);
                video.SoftDelete();
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var visible = items
            .Where(v => !v.IsDeleted)
            .OrderByDescending(v => v.CreatedAt)
            .ToList();

        var summaries = new List<VideoSummaryDto>(visible.Count);
        foreach (var video in visible)
        {
            summaries.Add(await MapSummaryAsync(video, cancellationToken));
        }

        return summaries;
    }

    public async Task<IReadOnlyList<VideoSummaryDto>> ListPublicFeedAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var items = await videos.ListPublicFeedAsync(search, cancellationToken);
        var summaries = new List<VideoSummaryDto>(items.Count);
        foreach (var video in items)
        {
            summaries.Add(await MapSummaryAsync(video, cancellationToken));
        }

        return summaries;
    }

    public async Task<VideoDetailDto> GetVideoAsync(
        Guid userId,
        Guid videoId,
        CancellationToken cancellationToken = default) =>
        await GetVideoForViewerAsync(userId, videoId, cancellationToken);

    public async Task<VideoDetailDto> GetVideoForViewerAsync(
        Guid? viewerUserId,
        Guid videoId,
        CancellationToken cancellationToken = default)
    {
        var video = await videos.GetByIdAsync(videoId, cancellationToken)
            ?? throw new NotFoundException("Video not found.");

        Guid? viewerChannelId = null;
        if (viewerUserId.HasValue)
        {
            try
            {
                viewerChannelId = await GetChannelIdForUserAsync(viewerUserId.Value, cancellationToken);
            }
            catch (NotFoundException)
            {
                viewerChannelId = null;
            }
        }

        if (!VideoAccessPolicy.CanView(video, viewerChannelId))
        {
            throw new NotFoundException("Video not found.");
        }

        var isOwner = viewerChannelId.HasValue && video.ChannelId == viewerChannelId.Value;
        return await MapDetailAsync(video, isOwner, cancellationToken);
    }

    public async Task<VideoDetailDto> UpdateVideoAsync(
        Guid userId,
        Guid videoId,
        UpdateVideoRequest request,
        CancellationToken cancellationToken = default)
    {
        var channelId = await GetChannelIdForUserAsync(userId, cancellationToken);
        var video = await videos.GetByIdForChannelAsync(videoId, channelId, cancellationToken)
            ?? throw new NotFoundException("Video not found.");

        if (video.IsDeleted)
        {
            throw new NotFoundException("Video not found.");
        }

        video.UpdateMetadata(request.Title, request.Description, request.Visibility);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await MapDetailAsync(video, isOwner: true, cancellationToken);
    }

    public async Task DeleteAsync(
        Guid userId,
        Guid videoId,
        CancellationToken cancellationToken = default)
    {
        var channelId = await GetChannelIdForUserAsync(userId, cancellationToken);
        var video = await videos.GetByIdForChannelAsync(videoId, channelId, cancellationToken)
            ?? throw new NotFoundException("Video not found.");

        if (video.IsDeleted)
        {
            return;
        }

        await DeleteVideoObjectsAsync(video, cancellationToken);
        video.SoftDelete();
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task DeleteVideoObjectsAsync(Video video, CancellationToken cancellationToken)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        if (!string.IsNullOrWhiteSpace(video.OriginalS3Key))
        {
            keys.Add(video.OriginalS3Key);
        }

        foreach (var rendition in video.Renditions)
        {
            keys.Add(rendition.S3Key);
        }

        if (video.Thumbnail is not null)
        {
            keys.Add(video.Thumbnail.S3Key);
        }

        foreach (var key in keys)
        {
            await objectStorage.DeleteObjectAsync(key, cancellationToken);
        }
    }

    private async Task<Guid> GetChannelIdForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("User not found.");

        if (user.Channel is null)
        {
            throw new NotFoundException("Channel not found for user.");
        }

        return user.Channel.Id;
    }

    private static void ValidateContentType(string contentType)
    {
        if (!AllowedContentTypes.Contains(contentType))
        {
            throw new ValidationException($"Content type '{contentType}' is not allowed.");
        }
    }

    private static void ValidateFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ValidationException("File name is required.");
        }

        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension))
        {
            throw new ValidationException("File name must include an extension.");
        }
    }

    private async Task<VideoSummaryDto> MapSummaryAsync(Video video, CancellationToken cancellationToken)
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
            video.Channel?.Name,
            video.Channel?.Slug);
    }

    private async Task<VideoDetailDto> MapDetailAsync(
        Video video,
        bool isOwner,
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

        var renditions = new List<VideoRenditionDto>();
        if (isOwner || video.Status == VideoStatus.Ready)
        {
            foreach (var rendition in video.Renditions.OrderByDescending(r => r.Quality))
            {
                var url = await objectStorage.CreatePresignedGetAsync(
                    rendition.S3Key,
                    TimeSpan.FromHours(6),
                    cancellationToken);
                renditions.Add(new VideoRenditionDto(rendition.Quality.ToString(), url, rendition.Width, rendition.Height));
            }
        }

        return new VideoDetailDto(
            video.Id,
            video.Title,
            video.Description,
            video.Visibility,
            video.Status,
            isOwner ? video.OriginalS3Key : null,
            video.CreatedAt,
            video.DurationSeconds,
            video.Width,
            video.Height,
            thumbnailUrl,
            video.FailureReason,
            renditions,
            video.Channel?.Name,
            video.Channel?.Slug,
            isOwner);
    }
}
