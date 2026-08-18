namespace YouTubeClone.Domain.Entities;

public class Channel
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public required string Name { get; set; }
    public required string Slug { get; set; }
    public string? Description { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User? User { get; set; }
    public ICollection<Video> Videos { get; set; } = new List<Video>();

    public static Channel CreateForUser(User user)
    {
        return new Channel
        {
            UserId = user.Id,
            Name = user.DisplayName,
            Slug = user.Username,
            Description = null
        };
    }
}
