using YouTubeClone.Domain.Enums;

namespace YouTubeClone.Domain.Entities;

public class Video
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ChannelId { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public VideoVisibility Visibility { get; set; } = VideoVisibility.Private;
    public VideoStatus Status { get; set; } = VideoStatus.Draft;
    public string? OriginalS3Key { get; set; }
    public int? DurationSeconds { get; set; }
    public int? Width { get; set; }
    public int? Height { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PublishedAt { get; set; }
    public string? FailureReason { get; set; }
    public bool IsDeleted { get; set; }

    public Channel? Channel { get; set; }
    public ICollection<VideoRendition> Renditions { get; set; } = new List<VideoRendition>();
    public VideoThumbnail? Thumbnail { get; set; }

    public static Video Create(Guid channelId, string title, string? description, VideoVisibility visibility)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        return new Video
        {
            ChannelId = channelId,
            Title = title.Trim(),
            Description = description?.Trim(),
            Visibility = visibility,
            Status = VideoStatus.Uploading
        };
    }
}
