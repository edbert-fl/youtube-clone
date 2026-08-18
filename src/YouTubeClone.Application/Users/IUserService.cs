using YouTubeClone.Application.Users;

namespace YouTubeClone.Application.Users;

public interface IUserService
{
    Task<UserProfileDto> GetOrCreateProfileAsync(
        string cognitoSub,
        string username,
        string displayName,
        CancellationToken cancellationToken = default);
}
