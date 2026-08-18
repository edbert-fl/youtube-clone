using YouTubeClone.Application.Abstractions;
using YouTubeClone.Domain.Entities;

namespace YouTubeClone.Application.Users;

public sealed class UserService(
    IUserRepository users,
    IUnitOfWork unitOfWork) : IUserService
{
    public async Task<UserProfileDto> GetOrCreateProfileAsync(
        string cognitoSub,
        string username,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        var existing = await users.GetByCognitoSubAsync(cognitoSub, cancellationToken);
        if (existing?.Channel is not null)
        {
            return MapProfile(existing, existing.Channel);
        }

        if (existing is not null)
        {
            var channel = Channel.CreateForUser(existing);
            await users.AddChannelAsync(channel, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return MapProfile(existing, channel);
        }

        var user = User.Create(cognitoSub, username, displayName);
        var newChannel = Channel.CreateForUser(user);

        await users.AddAsync(user, cancellationToken);
        await users.AddChannelAsync(newChannel, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return MapProfile(user, newChannel);
    }

    private static UserProfileDto MapProfile(User user, Channel channel) =>
        new(user.Id, user.Username, user.DisplayName, channel.Id, channel.Slug);
}
