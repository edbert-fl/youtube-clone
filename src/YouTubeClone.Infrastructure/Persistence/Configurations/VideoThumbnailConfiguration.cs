using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YouTubeClone.Domain.Entities;

namespace YouTubeClone.Infrastructure.Persistence.Configurations;

public class VideoThumbnailConfiguration : IEntityTypeConfiguration<VideoThumbnail>
{
    public void Configure(EntityTypeBuilder<VideoThumbnail> builder)
    {
        builder.ToTable("video_thumbnails");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.S3Key).HasMaxLength(512).IsRequired();
        builder.HasIndex(x => x.VideoId).IsUnique();
    }
}
