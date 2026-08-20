namespace YouTubeClone.Application.Auth;

public sealed record AuthenticatedUserDto(string Subject, string Username, string DisplayName);
