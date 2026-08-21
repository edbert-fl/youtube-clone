using Microsoft.EntityFrameworkCore;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Infrastructure.Persistence;

namespace YouTubeClone.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    public Task<User?> GetByCognitoSubAsync(string cognitoSub, CancellationToken cancellationToken = default) =>
        db.Users
            .Include(u => u.Channel)
            .FirstOrDefaultAsync(u => u.CognitoSub == cognitoSub, cancellationToken);

    public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
        db.Users
            .Include(u => u.Channel)
            .FirstOrDefaultAsync(u => u.Username == username, cancellationToken);

    public Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        db.Users
            .Include(u => u.Channel)
            .FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

    public Task<Channel?> GetChannelBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
        db.Channels
            .FirstOrDefaultAsync(c => c.Slug == slug, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await db.Users.AddAsync(user, cancellationToken);
    }

    public async Task AddChannelAsync(Channel channel, CancellationToken cancellationToken = default)
    {
        await db.Channels.AddAsync(channel, cancellationToken);
    }
}
