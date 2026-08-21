using YouTubeClone.Domain.Entities;

namespace YouTubeClone.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> GetByCognitoSubAsync(string cognitoSub, CancellationToken cancellationToken = default);

    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);

    Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Channel?> GetChannelBySlugAsync(string slug, CancellationToken cancellationToken = default);

    Task AddAsync(User user, CancellationToken cancellationToken = default);

    Task AddChannelAsync(Channel channel, CancellationToken cancellationToken = default);
}
