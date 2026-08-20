using System.Net;
using System.Net.Http.Json;
using System.Text;
using FluentAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Application.Processing;
using YouTubeClone.Application.Videos;
using YouTubeClone.Domain.Enums;
using YouTubeClone.Infrastructure.Persistence;
using YouTubeClone.IntegrationTests.Fakes;
using YouTubeClone.IntegrationTests.Support;

namespace YouTubeClone.IntegrationTests;

public class TranscodeFlowTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("youtube_clone_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private InMemoryObjectStorage _storage = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _storage = new InMemoryObjectStorage();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
                builder.UseSetting("ApplyMigrationsOnStartup", "true");
                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<IObjectStorage>();
                    services.RemoveAll<IJobQueue>();
                    services.AddSingleton(_storage);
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
        _client.DefaultRequestHeaders.Add("X-Test-User", TestAuthHandler.DefaultUsername);
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task CorruptUpload_MarksFailedAfterFinalRetry()
    {
        if (!TestTooling.FfmpegAvailable())
        {
            return;
        }

        await _client.GetAsync("/api/me");
        var created = await CreateAndCompleteAsync(Encoding.UTF8.GetBytes("not-a-video"));

        using var scope = _factory.Services.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<ITranscodeJobHandler>();
        var job = new ReceivedTranscodeJob(
            new TranscodeJobMessage(created.VideoId, created.OriginalS3Key, DateTimeOffset.UtcNow),
            "receipt",
            TranscodeJobHandler.MaxReceiveCount);

        var act = () => handler.HandleAsync(job);
        await act.Should().ThrowAsync<InvalidOperationException>();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var video = await db.Videos.AsNoTracking().SingleAsync(v => v.Id == created.VideoId);
        video.Status.Should().Be(VideoStatus.Failed);
        video.FailureReason.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task CorruptUpload_OnEarlyRetry_StaysProcessing()
    {
        if (!TestTooling.FfmpegAvailable())
        {
            return;
        }

        await _client.GetAsync("/api/me");
        var created = await CreateAndCompleteAsync(Encoding.UTF8.GetBytes("not-a-video"));

        using var scope = _factory.Services.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<ITranscodeJobHandler>();
        var job = new ReceivedTranscodeJob(
            new TranscodeJobMessage(created.VideoId, created.OriginalS3Key, DateTimeOffset.UtcNow),
            "receipt",
            1);

        var act = () => handler.HandleAsync(job);
        await act.Should().ThrowAsync<InvalidOperationException>();

        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var video = await db.Videos.AsNoTracking().SingleAsync(v => v.Id == created.VideoId);
        video.Status.Should().Be(VideoStatus.Processing);
        video.FailureReason.Should().BeNull();
    }

    private async Task<CreateVideoResponse> CreateAndCompleteAsync(byte[] payload)
    {
        var createResponse = await _client.PostAsJsonAsync("/api/videos", new
        {
            title = "Corrupt clip",
            description = (string?)null,
            visibility = "Private",
            contentType = "video/mp4",
            fileName = "clip.mp4"
        });

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateVideoResponse>(TestJson.Options);
        created.Should().NotBeNull();

        _storage.PutObject(created!.OriginalS3Key, payload);

        var completeResponse = await _client.PostAsync($"/api/videos/{created.VideoId}/complete", null);
        completeResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        return created;
    }
}
