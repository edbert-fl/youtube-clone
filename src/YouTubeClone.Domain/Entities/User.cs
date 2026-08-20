namespace YouTubeClone.Domain.Entities;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string CognitoSub { get; set; }
    public required string Username { get; set; }
    public required string DisplayName { get; set; }
    public string? PasswordHash { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Channel? Channel { get; set; }

    public static User Create(string cognitoSub, string username, string displayName)
    {
        if (string.IsNullOrWhiteSpace(cognitoSub))
        {
            throw new ArgumentException("Cognito sub is required.", nameof(cognitoSub));
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("Username is required.", nameof(username));
        }

        return new User
        {
            CognitoSub = cognitoSub.Trim(),
            Username = username.Trim().ToLowerInvariant(),
            DisplayName = displayName.Trim()
        };
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        }

        PasswordHash = passwordHash;
    }
}
