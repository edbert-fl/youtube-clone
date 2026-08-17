using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YouTubeClone.Domain.Entities;

namespace YouTubeClone.Infrastructure.Persistence.Configurations;

public class VideoConfiguration : IEntityTypeConfiguration<Video>
{
    public void Configure(EntityTypeBuilder<Video> builder)
    {
        builder.ToTable("videos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(5000);
        builder.Property(x => x.OriginalS3Key).HasMaxLength(512);
        builder.Property(x => x.FailureReason).HasMaxLength(2000);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
        builder.Property(x => x.Visibility).HasConversion<string>().HasMaxLength(32);
        builder.HasIndex(x => new { x.Status, x.CreatedAt });
        builder.HasIndex(x => new { x.ChannelId, x.CreatedAt });
        builder.HasOne(x => x.Channel)
            .WithMany(x => x.Videos)
            .HasForeignKey(x => x.ChannelId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Thumbnail)
            .WithOne(x => x.Video)
            .HasForeignKey<VideoThumbnail>(x => x.VideoId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
