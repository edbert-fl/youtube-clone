namespace YouTubeClone.Application.Users;

public sealed record UserProfileDto(
    Guid Id,
    string Username,
    string DisplayName,
    Guid ChannelId,
    string ChannelSlug);
