using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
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

public class VideoUploadTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithDatabase("youtube_clone_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    private InMemoryObjectStorage _storage = null!;
    private InMemoryJobQueue _queue = null!;
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _storage = new InMemoryObjectStorage();
        _queue = new InMemoryJobQueue();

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
                    services.AddSingleton(_queue);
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
    public async Task CreatePutComplete_SetsUploadedStatusAndEnqueuesJob()
    {
        await _client.GetAsync("/api/me");

        var createResponse = await _client.PostAsJsonAsync("/api/videos", new
        {
            title = "My clip",
            description = "desc",
            visibility = "Private",
            contentType = "video/mp4",
            fileName = "clip.mp4"
        });

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateVideoResponse>(TestJson.Options);
        created.Should().NotBeNull();
        created!.OriginalS3Key.Should().StartWith("uploads/");

        _storage.PutObject(created.OriginalS3Key, Encoding.UTF8.GetBytes("fake-video"));

        var completeResponse = await _client.PostAsync($"/api/videos/{created.VideoId}/complete", null);
        completeResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var detail = await completeResponse.Content.ReadFromJsonAsync<VideoDetailDto>(TestJson.Options);
        detail!.Status.Should().Be(VideoStatus.Uploaded);
        _queue.Messages.Should().ContainSingle(m => m.VideoId == created.VideoId);

        var listResponse = await _client.GetAsync("/api/videos");
        var videos = await listResponse.Content.ReadFromJsonAsync<List<VideoSummaryDto>>(TestJson.Options);
        videos.Should().ContainSingle(v => v.Id == created.VideoId && v.Status == VideoStatus.Uploaded);
    }

    [Fact]
    public async Task Complete_WithoutObject_Returns400()
    {
        await _client.GetAsync("/api/me");

        var createResponse = await _client.PostAsJsonAsync("/api/videos", new
        {
            title = "Missing file",
            description = (string?)null,
            visibility = "Private",
            contentType = "video/mp4",
            fileName = "missing.mp4"
        });

        var created = await createResponse.Content.ReadFromJsonAsync<CreateVideoResponse>(TestJson.Options);

        var completeResponse = await _client.PostAsync($"/api/videos/{created!.VideoId}/complete", null);
        completeResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Complete_Twice_IsIdempotent()
    {
        await _client.GetAsync("/api/me");

        var createResponse = await _client.PostAsJsonAsync("/api/videos", new
        {
            title = "Twice",
            description = (string?)null,
            visibility = "Private",
            contentType = "video/mp4",
            fileName = "twice.mp4"
        });

        var created = await createResponse.Content.ReadFromJsonAsync<CreateVideoResponse>(TestJson.Options);
        _storage.PutObject(created!.OriginalS3Key, [1, 2, 3]);

        var first = await _client.PostAsync($"/api/videos/{created.VideoId}/complete", null);
        var second = await _client.PostAsync($"/api/videos/{created.VideoId}/complete", null);

        first.StatusCode.Should().Be(HttpStatusCode.OK);
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        _queue.Messages.Count(m => m.VideoId == created.VideoId).Should().Be(1);
    }

    [Fact]
    public async Task Create_WithoutAuth_Returns401()
    {
        var anonymous = _factory.CreateClient();
        var response = await anonymous.PostAsJsonAsync("/api/videos", new
        {
            title = "Nope",
            description = (string?)null,
            visibility = "Private",
            contentType = "video/mp4",
            fileName = "nope.mp4"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Patch_ByOtherUser_Returns404()
    {
        await _client.GetAsync("/api/me");

        var createResponse = await _client.PostAsJsonAsync("/api/videos", new
        {
            title = "Owner video",
            description = (string?)null,
            visibility = "Private",
            contentType = "video/mp4",
            fileName = "owner.mp4"
        });

        var created = await createResponse.Content.ReadFromJsonAsync<CreateVideoResponse>(TestJson.Options);

        var otherClient = _factory.CreateClient();
        otherClient.DefaultRequestHeaders.Add("X-Test-User", "otheruser");
        await otherClient.GetAsync("/api/me");

        var patchResponse = await otherClient.PatchAsJsonAsync($"/api/videos/{created!.VideoId}", new
        {
            title = "Hacked",
            description = "nope",
            visibility = "Public"
        });

        patchResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Upload_RefreshDuringPut_DeletesIncompleteSession()
    {
        await _client.GetAsync("/api/me");
        var created = await CreateVideoAsync("Interrupted");

        var deleteResponse = await _client.DeleteAsync($"/api/videos/{created.VideoId}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var listResponse = await _client.GetAsync("/api/videos");
        var videos = await listResponse.Content.ReadFromJsonAsync<List<VideoSummaryDto>>(TestJson.Options);
        videos.Should().NotContain(v => v.Id == created.VideoId);

        var completeResponse = await _client.PostAsync($"/api/videos/{created.VideoId}/complete", null);
        completeResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        _queue.Messages.Should().BeEmpty();
    }

    [Fact]
    public async Task Upload_RefreshAfterPut_CompletesUpload()
    {
        await _client.GetAsync("/api/me");
        var created = await CreateVideoAsync("Finished put");
        _storage.PutObject(created.OriginalS3Key, [1, 2, 3, 4]);

        var completeResponse = await _client.PostAsync($"/api/videos/{created.VideoId}/complete", null);
        completeResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var detail = await completeResponse.Content.ReadFromJsonAsync<VideoDetailDto>(TestJson.Options);
        detail!.Status.Should().Be(VideoStatus.Uploaded);

        var listResponse = await _client.GetAsync("/api/videos");
        var videos = await listResponse.Content.ReadFromJsonAsync<List<VideoSummaryDto>>(TestJson.Options);
        videos.Should().ContainSingle(v => v.Id == created.VideoId && v.Status == VideoStatus.Uploaded);
    }

    private async Task<CreateVideoResponse> CreateVideoAsync(string title)
    {
        var createResponse = await _client.PostAsJsonAsync("/api/videos", new
        {
            title,
            description = (string?)null,
            visibility = "Private",
            contentType = "video/mp4",
            fileName = "clip.mp4"
        });

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateVideoResponse>(TestJson.Options);
        created.Should().NotBeNull();
        return created!;
    }

    [Fact]
    public async Task List_AbandonsIncompleteUploadingVideos()
    {
        await _client.GetAsync("/api/me");

        var createResponse = await _client.PostAsJsonAsync("/api/videos", new
        {
            title = "Abandoned",
            description = (string?)null,
            visibility = "Private",
            contentType = "video/mp4",
            fileName = "abandoned.mp4"
        });

        var created = await createResponse.Content.ReadFromJsonAsync<CreateVideoResponse>(TestJson.Options);

        var listResponse = await _client.GetAsync("/api/videos");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var videos = await listResponse.Content.ReadFromJsonAsync<List<VideoSummaryDto>>(TestJson.Options);
        videos.Should().NotContain(v => v.Id == created!.VideoId);

        var getResponse = await _client.GetAsync($"/api/videos/{created!.VideoId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_UploadingVideo_IsIdempotent()
    {
        await _client.GetAsync("/api/me");

        var createResponse = await _client.PostAsJsonAsync("/api/videos", new
        {
            title = "Cancel me",
            description = (string?)null,
            visibility = "Private",
            contentType = "video/mp4",
            fileName = "cancel.mp4"
        });

        var created = await createResponse.Content.ReadFromJsonAsync<CreateVideoResponse>(TestJson.Options);

        var first = await _client.DeleteAsync($"/api/videos/{created!.VideoId}");
        var second = await _client.DeleteAsync($"/api/videos/{created.VideoId}");

        first.StatusCode.Should().Be(HttpStatusCode.NoContent);
        second.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Delete_ByOtherUser_Returns404()
    {
        await _client.GetAsync("/api/me");

        var createResponse = await _client.PostAsJsonAsync("/api/videos", new
        {
            title = "Owner video",
            description = (string?)null,
            visibility = "Private",
            contentType = "video/mp4",
            fileName = "owner.mp4"
        });

        var created = await createResponse.Content.ReadFromJsonAsync<CreateVideoResponse>(TestJson.Options);

        var otherClient = _factory.CreateClient();
        otherClient.DefaultRequestHeaders.Add("X-Test-User", "otheruser");
        await otherClient.GetAsync("/api/me");

        var deleteResponse = await otherClient.DeleteAsync($"/api/videos/{created!.VideoId}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_ProcessingVideo_HidesFromList()
    {
        await _client.GetAsync("/api/me");
        var created = await CreateVideoAsync("Processing delete");
        _storage.PutObject(created.OriginalS3Key, [1, 2, 3]);

        var completeResponse = await _client.PostAsync($"/api/videos/{created.VideoId}/complete", null);
        completeResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var video = await db.Videos.SingleAsync(v => v.Id == created.VideoId);
            video.MarkProcessing();
            await db.SaveChangesAsync();
        }

        var deleteResponse = await _client.DeleteAsync($"/api/videos/{created.VideoId}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var listResponse = await _client.GetAsync("/api/videos");
        var videos = await listResponse.Content.ReadFromJsonAsync<List<VideoSummaryDto>>(TestJson.Options);
        videos.Should().NotContain(v => v.Id == created.VideoId);

        var getResponse = await _client.GetAsync($"/api/videos/{created.VideoId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_RemovesObjectsFromStorage()
    {
        await _client.GetAsync("/api/me");
        var created = await CreateVideoAsync("Storage cleanup");
        _storage.PutObject(created.OriginalS3Key, [1, 2, 3]);

        var hqKey = $"videos/{created.VideoId}/hq.mp4";
        var lqKey = $"videos/{created.VideoId}/lq.mp4";
        var thumbKey = $"videos/{created.VideoId}/thumb.jpg";
        _storage.PutObject(hqKey, [4, 5]);
        _storage.PutObject(lqKey, [6]);
        _storage.PutObject(thumbKey, [7, 8]);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var video = await db.Videos
                .Include(v => v.Renditions)
                .Include(v => v.Thumbnail)
                .SingleAsync(v => v.Id == created.VideoId);

            db.VideoRenditions.AddRange(
                new VideoRendition
                {
                    VideoId = video.Id,
                    Quality = RenditionQuality.Hq,
                    S3Key = hqKey,
                    Width = 1280,
                    Height = 720,
                    Bitrate = 5000,
                    SizeBytes = 2
                },
                new VideoRendition
                {
                    VideoId = video.Id,
                    Quality = RenditionQuality.Lq,
                    S3Key = lqKey,
                    Width = 854,
                    Height = 480,
                    Bitrate = 1000,
                    SizeBytes = 1
                });

            db.VideoThumbnails.Add(new VideoThumbnail
            {
                VideoId = video.Id,
                S3Key = thumbKey,
                Width = 1280,
                Height = 720
            });

            await db.SaveChangesAsync();
        }

        _storage.Objects.Should().ContainKey(created.OriginalS3Key);

        var deleteResponse = await _client.DeleteAsync($"/api/videos/{created.VideoId}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        _storage.Objects.Should().NotContainKey(created.OriginalS3Key);
        _storage.Objects.Should().NotContainKey(hqKey);
        _storage.Objects.Should().NotContainKey(lqKey);
        _storage.Objects.Should().NotContainKey(thumbKey);
    }
}
