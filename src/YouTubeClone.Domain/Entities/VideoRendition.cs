using YouTubeClone.Domain.Enums;

namespace YouTubeClone.Domain.Entities;

public class VideoRendition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VideoId { get; set; }
    public RenditionQuality Quality { get; set; }
    public required string S3Key { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public int? Bitrate { get; set; }
    public long SizeBytes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Video? Video { get; set; }
}
