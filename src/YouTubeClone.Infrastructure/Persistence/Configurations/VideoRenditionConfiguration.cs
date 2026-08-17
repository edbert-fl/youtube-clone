using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YouTubeClone.Domain.Entities;

namespace YouTubeClone.Infrastructure.Persistence.Configurations;

public class VideoRenditionConfiguration : IEntityTypeConfiguration<VideoRendition>
{
    public void Configure(EntityTypeBuilder<VideoRendition> builder)
    {
        builder.ToTable("video_renditions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.S3Key).HasMaxLength(512).IsRequired();
        builder.Property(x => x.Quality).HasConversion<string>().HasMaxLength(16);
        builder.HasIndex(x => new { x.VideoId, x.Quality }).IsUnique();
        builder.HasOne(x => x.Video)
            .WithMany(x => x.Renditions)
            .HasForeignKey(x => x.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
