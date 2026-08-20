using System.Text.RegularExpressions;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Application.Common;
using YouTubeClone.Domain.Entities;

namespace YouTubeClone.Application.Auth;

public sealed class AuthService(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork) : IAuthService
{
    private static readonly Regex UsernamePattern = new("^[a-z0-9_]{3,32}$", RegexOptions.Compiled);

    public async Task<AuthenticatedUserDto> RegisterAsync(
        string username,
        string displayName,
        string password,
        CancellationToken cancellationToken = default)
    {
        var normalizedUsername = NormalizeUsername(username);
        var normalizedDisplayName = NormalizeDisplayName(displayName);
        ValidatePassword(password);

        var existing = await users.GetByUsernameAsync(normalizedUsername, cancellationToken);
        if (existing is not null)
        {
            if (existing.PasswordHash is not null)
            {
                throw new ConflictException("That username is already taken.");
            }

            existing.DisplayName = normalizedDisplayName;
            existing.SetPasswordHash(passwordHasher.Hash(password));
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Map(existing);
        }

        var user = User.Create($"local-{Guid.NewGuid():N}", normalizedUsername, normalizedDisplayName);
        user.SetPasswordHash(passwordHasher.Hash(password));
        var channel = Channel.CreateForUser(user);

        await users.AddAsync(user, cancellationToken);
        await users.AddChannelAsync(channel, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(user);
    }

    public async Task<AuthenticatedUserDto> LoginAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            throw new UnauthorizedAccessException("Invalid username or password.");
        }

        var user = await users.GetByUsernameAsync(username.Trim().ToLowerInvariant(), cancellationToken);
        if (user?.PasswordHash is null || !passwordHasher.Verify(user.PasswordHash, password))
        {
            throw new UnauthorizedAccessException("Invalid username or password.");
        }

        return Map(user);
    }

    private static AuthenticatedUserDto Map(User user) =>
        new(user.CognitoSub, user.Username, user.DisplayName);

    private static string NormalizeUsername(string username)
    {
        var value = username.Trim().ToLowerInvariant();
        if (!UsernamePattern.IsMatch(value))
        {
            throw new ValidationException("Username must be 3–32 characters: letters, numbers, or underscores.");
        }

        return value;
    }

    private static string NormalizeDisplayName(string displayName)
    {
        var value = displayName.Trim();
        if (value.Length is < 1 or > 128)
        {
            throw new ValidationException("Display name is required.");
        }

        return value;
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8 || password.Length > 128)
        {
            throw new ValidationException("Password must be at least 8 characters.");
        }
    }
}
