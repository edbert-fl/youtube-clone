namespace YouTubeClone.Domain.Entities;

public class VideoThumbnail
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid VideoId { get; set; }
    public required string S3Key { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }

    public Video? Video { get; set; }
}
