namespace YouTubeClone.Infrastructure.Options;

public sealed class DevAuthOptions
{
    public const string SectionName = "DevAuth";

    public bool Enabled { get; set; } = true;

    public string Issuer { get; set; } = "youtube-clone-local";

    public string Audience { get; set; } = "youtube-clone-api";

    public string SigningKey { get; set; } = "local-dev-signing-key-change-me-32chars!";
}
