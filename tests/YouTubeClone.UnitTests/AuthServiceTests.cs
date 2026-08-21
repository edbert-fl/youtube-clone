using FluentAssertions;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Application.Auth;
using YouTubeClone.Application.Common;
using YouTubeClone.Domain.Entities;

namespace YouTubeClone.UnitTests;

public class AuthServiceTests
{
    private readonly FakeUsers _users = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly AuthService _service;

    public AuthServiceTests()
    {
        _service = new AuthService(_users, new FakePasswordHasher(), _unitOfWork);
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("this_username_is_way_too_long_for_the_rule")]
    [InlineData("bad-chars")]
    [InlineData("has spaces")]
    public async Task Register_InvalidUsername_Throws(string username)
    {
        var act = () => _service.RegisterAsync(username, "Name", "password1");

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234567")]
    public async Task Register_ShortPassword_Throws(string password)
    {
        var act = () => _service.RegisterAsync("validuser", "Name", password);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Register_NormalizesUsernameToLowercase()
    {
        var user = await _service.RegisterAsync("My_User", "My User", "password1");

        user.Username.Should().Be("my_user");
    }

    [Fact]
    public async Task Login_LegacyUserWithoutPassword_ReturnsUnauthorized()
    {
        var legacy = User.Create("dev-legacy", "legacy", "Legacy User");
        _users.Users.Add(legacy);

        var act = () => _service.LoginAsync("legacy", "password1");

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    private sealed class FakeUsers : IUserRepository
    {
        public List<User> Users { get; } = [];

        public Task<User?> GetByCognitoSubAsync(string cognitoSub, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.FirstOrDefault(u => u.CognitoSub == cognitoSub));

        public Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.FirstOrDefault(u => u.Username == username));

        public Task<User?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.FirstOrDefault(u => u.Id == userId));

        public Task<Channel?> GetChannelBySlugAsync(string slug, CancellationToken cancellationToken = default) =>
            Task.FromResult<Channel?>(null);

        public async Task AddAsync(User user, CancellationToken cancellationToken = default)
        {
            Users.Add(user);
            await Task.CompletedTask;
        }

        public Task AddChannelAsync(Channel channel, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => $"hash:{password}";

        public bool Verify(string passwordHash, string password) => passwordHash == $"hash:{password}";
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);
    }
}
