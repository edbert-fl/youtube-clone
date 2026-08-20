using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using YouTubeClone.Application.Users;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Infrastructure.Persistence;

namespace YouTubeClone.IntegrationTests;

public class AuthTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("youtube_clone_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
                builder.UseSetting("ApplyMigrationsOnStartup", "true");
            });

        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task Register_ThenLogin_ReturnsTokenAndProfile()
    {
        var register = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            username = "alice",
            displayName = "Alice",
            password = "password1"
        });

        register.StatusCode.Should().Be(HttpStatusCode.OK);
        var registered = await register.Content.ReadFromJsonAsync<AuthToken>();
        registered!.AccessToken.Should().NotBeNullOrWhiteSpace();

        var login = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            username = "alice",
            password = "password1"
        });

        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var loggedIn = await login.Content.ReadFromJsonAsync<AuthToken>();

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", loggedIn!.AccessToken);

        var me = await _client.GetFromJsonAsync<UserProfileDto>("/api/me");
        me!.Username.Should().Be("alice");
        me.DisplayName.Should().Be("Alice");
    }

    [Fact]
    public async Task Register_DuplicateUsername_ReturnsConflict()
    {
        var payload = new { username = "bob", displayName = "Bob", password = "password1" };
        (await _client.PostAsJsonAsync("/api/auth/register", payload)).StatusCode.Should().Be(HttpStatusCode.OK);

        var duplicate = await _client.PostAsJsonAsync("/api/auth/register", payload);
        duplicate.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Login_WrongPassword_ReturnsUnauthorized()
    {
        await _client.PostAsJsonAsync("/api/auth/register", new
        {
            username = "carol",
            displayName = "Carol",
            password = "password1"
        });

        var login = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            username = "carol",
            password = "nope-nope"
        });

        login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_PasswordlessExistingUser_SetsPassword()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = User.Create("dev-demo", "demo", "Demo User");
            db.Users.Add(user);
            db.Channels.Add(Channel.CreateForUser(user));
            await db.SaveChangesAsync();
        }

        var register = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            username = "demo",
            displayName = "Demo User",
            password = "password1"
        });

        register.StatusCode.Should().Be(HttpStatusCode.OK);

        var login = await _client.PostAsJsonAsync("/api/auth/login", new
        {
            username = "demo",
            password = "password1"
        });

        login.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Register_ConcurrentSameUsername_CreatesSingleAccount()
    {
        const int attempts = 8;
        var tasks = Enumerable.Range(0, attempts)
            .Select(_ => _client.PostAsJsonAsync("/api/auth/register", new
            {
                username = "raceuser",
                displayName = "Race User",
                password = "password1"
            }))
            .ToArray();

        var responses = await Task.WhenAll(tasks);
        responses.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(1);
        responses.Count(r => r.IsSuccessStatusCode).Should().Be(1);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = await db.Users.Where(u => u.Username == "raceuser").ToListAsync();
        users.Should().ContainSingle();
        users[0].PasswordHash.Should().NotBeNullOrWhiteSpace();
    }

    private sealed record AuthToken(string AccessToken);
}
