using Microsoft.EntityFrameworkCore;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Domain.Enums;
using YouTubeClone.Infrastructure.Persistence;

namespace YouTubeClone.Infrastructure.Persistence.Repositories;

public sealed class VideoRepository(AppDbContext db) : IVideoRepository
{
    public Task<Video?> GetByIdAsync(Guid videoId, CancellationToken cancellationToken = default) =>
        db.Videos
            .Include(v => v.Renditions)
            .Include(v => v.Thumbnail)
            .Include(v => v.Channel)
            .FirstOrDefaultAsync(v => v.Id == videoId, cancellationToken);

    public Task<Video?> GetByIdForChannelAsync(
        Guid videoId,
        Guid channelId,
        CancellationToken cancellationToken = default) =>
        db.Videos
            .Include(v => v.Renditions)
            .Include(v => v.Thumbnail)
            .Include(v => v.Channel)
            .FirstOrDefaultAsync(
                v => v.Id == videoId && v.ChannelId == channelId,
                cancellationToken);

    public async Task<IReadOnlyList<Video>> ListByChannelAsync(
        Guid channelId,
        CancellationToken cancellationToken = default) =>
        await db.Videos
            .Include(v => v.Thumbnail)
            .Include(v => v.Channel)
            .Where(v => v.ChannelId == channelId)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Video>> ListPublicFeedAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = db.Videos
            .Include(v => v.Thumbnail)
            .Include(v => v.Channel)
            .Where(v => !v.IsDeleted
                && v.Status == VideoStatus.Ready
                && v.Visibility == VideoVisibility.Public);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = $"%{search.Trim()}%";
            query = query.Where(v => EF.Functions.ILike(v.Title, term));
        }

        return await query
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Video>> ListPublicByChannelAsync(
        Guid channelId,
        CancellationToken cancellationToken = default) =>
        await db.Videos
            .Include(v => v.Thumbnail)
            .Include(v => v.Channel)
            .Where(v => !v.IsDeleted
                && v.ChannelId == channelId
                && v.Status == VideoStatus.Ready
                && v.Visibility == VideoVisibility.Public)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Video video, CancellationToken cancellationToken = default)
    {
        await db.Videos.AddAsync(video, cancellationToken);
    }

    public void ReplaceOutputs(Video video, IReadOnlyList<VideoRendition> renditions, VideoThumbnail thumbnail)
    {
        if (video.Renditions.Count > 0)
        {
            db.VideoRenditions.RemoveRange(video.Renditions.ToList());
            video.Renditions.Clear();
        }

        if (video.Thumbnail is not null)
        {
            db.VideoThumbnails.Remove(video.Thumbnail);
            video.Thumbnail = null;
        }

        foreach (var rendition in renditions)
        {
            rendition.VideoId = video.Id;
            video.Renditions.Add(rendition);
            db.VideoRenditions.Add(rendition);
        }

        thumbnail.VideoId = video.Id;
        video.Thumbnail = thumbnail;
        db.VideoThumbnails.Add(thumbnail);
    }
}
