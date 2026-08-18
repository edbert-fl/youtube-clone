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

    public void AssignOriginalKey(string s3Key)
    {
        if (string.IsNullOrWhiteSpace(s3Key))
        {
            throw new ArgumentException("S3 key is required.", nameof(s3Key));
        }

        if (Status is not (VideoStatus.Uploading or VideoStatus.Uploaded))
        {
            throw new InvalidOperationException($"Cannot assign upload key when status is {Status}.");
        }

        OriginalS3Key = s3Key;
    }

    public void MarkUploaded()
    {
        if (Status == VideoStatus.Uploaded)
        {
            return;
        }

        if (Status != VideoStatus.Uploading)
        {
            throw new InvalidOperationException($"Cannot mark uploaded when status is {Status}.");
        }

        if (string.IsNullOrWhiteSpace(OriginalS3Key))
        {
            throw new InvalidOperationException("Original S3 key must be set before marking uploaded.");
        }

        Status = VideoStatus.Uploaded;
    }

    public void UpdateMetadata(string title, string? description, VideoVisibility visibility)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title is required.", nameof(title));
        }

        Title = title.Trim();
        Description = description?.Trim();
        Visibility = visibility;
    }

    public void SoftDelete()
    {
        IsDeleted = true;
    }
}
