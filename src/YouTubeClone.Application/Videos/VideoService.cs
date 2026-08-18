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
            return MapDetail(video);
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

        video.MarkUploaded();
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await jobQueue.EnqueueTranscodeAsync(
            new TranscodeJobMessage(video.Id, video.OriginalS3Key, DateTimeOffset.UtcNow),
            cancellationToken);

        return MapDetail(video);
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
                video.SoftDelete();
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return items
            .Where(v => !v.IsDeleted)
            .OrderByDescending(v => v.CreatedAt)
            .Select(MapSummary)
            .ToList();
    }

    public async Task<VideoDetailDto> GetVideoAsync(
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

        return MapDetail(video);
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

        return MapDetail(video);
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

        video.SoftDelete();
        await unitOfWork.SaveChangesAsync(cancellationToken);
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

    private static VideoSummaryDto MapSummary(Video video) =>
        new(video.Id, video.Title, video.Visibility, video.Status, video.CreatedAt);

    private static VideoDetailDto MapDetail(Video video) =>
        new(
            video.Id,
            video.Title,
            video.Description,
            video.Visibility,
            video.Status,
            video.OriginalS3Key,
            video.CreatedAt);
}
