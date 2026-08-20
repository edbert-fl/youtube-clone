using Microsoft.EntityFrameworkCore;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Infrastructure.Persistence;

namespace YouTubeClone.Infrastructure.Persistence.Repositories;

public sealed class VideoRepository(AppDbContext db) : IVideoRepository
{
    public Task<Video?> GetByIdAsync(Guid videoId, CancellationToken cancellationToken = default) =>
        db.Videos
            .Include(v => v.Renditions)
            .Include(v => v.Thumbnail)
            .FirstOrDefaultAsync(v => v.Id == videoId, cancellationToken);

    public Task<Video?> GetByIdForChannelAsync(
        Guid videoId,
        Guid channelId,
        CancellationToken cancellationToken = default) =>
        db.Videos
            .Include(v => v.Renditions)
            .Include(v => v.Thumbnail)
            .FirstOrDefaultAsync(
                v => v.Id == videoId && v.ChannelId == channelId,
                cancellationToken);

    public async Task<IReadOnlyList<Video>> ListByChannelAsync(
        Guid channelId,
        CancellationToken cancellationToken = default) =>
        await db.Videos
            .Include(v => v.Thumbnail)
            .Where(v => v.ChannelId == channelId)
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
