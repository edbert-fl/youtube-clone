using Microsoft.EntityFrameworkCore;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Infrastructure.Persistence;

namespace YouTubeClone.Infrastructure.Persistence.Repositories;

public sealed class VideoRepository(AppDbContext db) : IVideoRepository
{
    public Task<Video?> GetByIdAsync(Guid videoId, CancellationToken cancellationToken = default) =>
        db.Videos.FirstOrDefaultAsync(v => v.Id == videoId, cancellationToken);

    public Task<Video?> GetByIdForChannelAsync(
        Guid videoId,
        Guid channelId,
        CancellationToken cancellationToken = default) =>
        db.Videos.FirstOrDefaultAsync(
            v => v.Id == videoId && v.ChannelId == channelId,
            cancellationToken);

    public async Task<IReadOnlyList<Video>> ListByChannelAsync(
        Guid channelId,
        CancellationToken cancellationToken = default) =>
        await db.Videos
            .Where(v => v.ChannelId == channelId)
            .OrderByDescending(v => v.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Video video, CancellationToken cancellationToken = default)
    {
        await db.Videos.AddAsync(video, cancellationToken);
    }
}
