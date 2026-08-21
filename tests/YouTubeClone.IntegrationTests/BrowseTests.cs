using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Application.Videos;
using YouTubeClone.Domain.Entities;
using YouTubeClone.Domain.Enums;
using YouTubeClone.Infrastructure.Persistence;
using YouTubeClone.IntegrationTests.Fakes;
using YouTubeClone.IntegrationTests.Support;

namespace YouTubeClone.IntegrationTests;

public class BrowseTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("youtube_clone_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private Guid _publicVideoId;
    private Guid _privateVideoId;
    private Guid _unlistedVideoId;
    private string _ownerSlug = "owner";

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
                builder.UseSetting("ApplyMigrationsOnStartup", "true");
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IObjectStorage>();
                    services.RemoveAll<IJobQueue>();
                    services.AddSingleton<InMemoryObjectStorage>();
                    services.AddSingleton<IObjectStorage>(sp => sp.GetRequiredService<InMemoryObjectStorage>());
                    services.AddSingleton<InMemoryJobQueue>();
                    services.AddSingleton<IJobQueue>(sp => sp.GetRequiredService<InMemoryJobQueue>());

                    services.AddAuthentication(options =>
                    {
                        options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                        options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                    }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                        TestAuthHandler.SchemeName,
                        _ => { });
                });
            });

        _client = _factory.CreateClient();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var owner = User.Create("dev-owner", _ownerSlug, "Owner");
        var channel = Channel.CreateForUser(owner);
        db.Users.Add(owner);
        db.Channels.Add(channel);

        _publicVideoId = SeedVideo(db, channel.Id, "Public Cat", VideoVisibility.Public);
        _privateVideoId = SeedVideo(db, channel.Id, "Private Cat", VideoVisibility.Private);
        _unlistedVideoId = SeedVideo(db, channel.Id, "Unlisted Cat", VideoVisibility.Unlisted);

        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task Feed_ReturnsOnlyPublicReadyVideos()
    {
        var response = await _client.GetAsync("/api/feed");
        response.EnsureSuccessStatusCode();
        var feed = await response.Content.ReadFromJsonAsync<List<VideoSummaryDto>>(TestJson.Options);
        feed.Should().ContainSingle(v => v.Id == _publicVideoId);
        feed.Should().NotContain(v => v.Id == _privateVideoId);
    }

    [Fact]
    public async Task Feed_SearchMatchesTitle()
    {
        var response = await _client.GetAsync("/api/feed?q=Public");
        response.EnsureSuccessStatusCode();
        var feed = await response.Content.ReadFromJsonAsync<List<VideoSummaryDto>>(TestJson.Options);
        feed.Should().ContainSingle(v => v.Id == _publicVideoId);
    }

    [Fact]
    public async Task GetVideo_AnonymousPrivate_Returns404()
    {
        var response = await _client.GetAsync($"/api/videos/{_privateVideoId}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetVideo_AnonymousUnlistedReady_Returns200()
    {
        var response = await _client.GetAsync($"/api/videos/{_unlistedVideoId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetVideo_OwnerPrivate_Returns200WithIsOwner()
    {
        var ownerClient = _factory.CreateClient();
        ownerClient.DefaultRequestHeaders.Add("X-Test-User", _ownerSlug);

        var response = await ownerClient.GetAsync($"/api/videos/{_privateVideoId}");
        response.EnsureSuccessStatusCode();
        var detail = await response.Content.ReadFromJsonAsync<VideoDetailDto>(TestJson.Options);
        detail!.IsOwner.Should().BeTrue();
    }

    [Fact]
    public async Task GetChannel_ReturnsPublicVideosOnly()
    {
        var response = await _client.GetAsync($"/api/channels/{_ownerSlug}");
        response.EnsureSuccessStatusCode();
        var channel = await response.Content.ReadFromJsonAsync<ChannelResponse>(TestJson.Options);
        channel!.Slug.Should().Be(_ownerSlug);
        channel.Videos.Should().ContainSingle(v => v.Id == _publicVideoId);
    }

    private static Guid SeedVideo(AppDbContext db, Guid channelId, string title, VideoVisibility visibility)
    {
        var video = Video.Create(channelId, title, null, visibility);
        video.AssignOriginalKey($"videos/{video.Id}/original.mp4");
        video.MarkUploaded();
        video.MarkProcessing();
        video.MarkReady(10, 1280, 720);
        db.Videos.Add(video);
        return video.Id;
    }

    private sealed record ChannelResponse(string Slug, List<VideoSummaryDto> Videos);
}
