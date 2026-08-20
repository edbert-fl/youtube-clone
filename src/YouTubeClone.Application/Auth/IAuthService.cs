namespace YouTubeClone.Application.Auth;

public interface IAuthService
{
    Task<AuthenticatedUserDto> RegisterAsync(
        string username,
        string displayName,
        string password,
        CancellationToken cancellationToken = default);

    Task<AuthenticatedUserDto> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default);
}
