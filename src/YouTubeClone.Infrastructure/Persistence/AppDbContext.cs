using Microsoft.EntityFrameworkCore;
using YouTubeClone.Domain.Entities;

namespace YouTubeClone.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Channel> Channels => Set<Channel>();
    public DbSet<Video> Videos => Set<Video>();
    public DbSet<VideoRendition> VideoRenditions => Set<VideoRendition>();
    public DbSet<VideoThumbnail> VideoThumbnails => Set<VideoThumbnail>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
