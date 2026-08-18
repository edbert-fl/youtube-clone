using System.Security.Claims;
using YouTubeClone.Api.Auth;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Application.Users;
using YouTubeClone.Application.Videos;

namespace YouTubeClone.Api.Endpoints;

public static class VideoEndpoints
{
    public static RouteGroupBuilder MapVideoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/videos")
            .RequireAuthorization();

        group.MapPost("/", async (
            CreateVideoRequest request,
            ClaimsPrincipal user,
            IUserService userService,
            IVideoService videoService,
            CancellationToken cancellationToken) =>
        {
            var profile = await userService.GetOrCreateProfileAsync(
                user.GetRequiredCognitoSub(),
                user.GetRequiredUsername(),
                user.GetDisplayName(),
                cancellationToken);

            var response = await videoService.CreateUploadSessionAsync(profile.Id, request, cancellationToken);
            return Results.Created($"/api/videos/{response.VideoId}", response);
        })
        .WithName("CreateVideo")
        .WithOpenApi();

        group.MapPost("/{videoId:guid}/complete", async (
            Guid videoId,
            ClaimsPrincipal user,
            IUserService userService,
            IVideoService videoService,
            CancellationToken cancellationToken) =>
        {
            var profile = await userService.GetOrCreateProfileAsync(
                user.GetRequiredCognitoSub(),
                user.GetRequiredUsername(),
                user.GetDisplayName(),
                cancellationToken);

            var response = await videoService.CompleteUploadAsync(profile.Id, videoId, cancellationToken);
            return Results.Ok(response);
        })
        .WithName("CompleteVideoUpload")
        .WithOpenApi();

        group.MapGet("/", async (
            ClaimsPrincipal user,
            IUserService userService,
            IVideoService videoService,
            CancellationToken cancellationToken) =>
        {
            var profile = await userService.GetOrCreateProfileAsync(
                user.GetRequiredCognitoSub(),
                user.GetRequiredUsername(),
                user.GetDisplayName(),
                cancellationToken);

            var videos = await videoService.ListMyVideosAsync(profile.Id, cancellationToken);
            return Results.Ok(videos);
        })
        .WithName("ListMyVideos")
        .WithOpenApi();

        group.MapGet("/{videoId:guid}", async (
            Guid videoId,
            ClaimsPrincipal user,
            IUserService userService,
            IVideoService videoService,
            CancellationToken cancellationToken) =>
        {
            var profile = await userService.GetOrCreateProfileAsync(
                user.GetRequiredCognitoSub(),
                user.GetRequiredUsername(),
                user.GetDisplayName(),
                cancellationToken);

            var response = await videoService.GetVideoAsync(profile.Id, videoId, cancellationToken);
            return Results.Ok(response);
        })
        .WithName("GetVideo")
        .WithOpenApi();

        group.MapPatch("/{videoId:guid}", async (
            Guid videoId,
            UpdateVideoRequest request,
            ClaimsPrincipal user,
            IUserService userService,
            IVideoService videoService,
            CancellationToken cancellationToken) =>
        {
            var profile = await userService.GetOrCreateProfileAsync(
                user.GetRequiredCognitoSub(),
                user.GetRequiredUsername(),
                user.GetDisplayName(),
                cancellationToken);

            var response = await videoService.UpdateVideoAsync(profile.Id, videoId, request, cancellationToken);
            return Results.Ok(response);
        })
        .WithName("UpdateVideo")
        .WithOpenApi();

        group.MapDelete("/{videoId:guid}", async (
            Guid videoId,
            ClaimsPrincipal user,
            IUserService userService,
            IVideoService videoService,
            CancellationToken cancellationToken) =>
        {
            var profile = await userService.GetOrCreateProfileAsync(
                user.GetRequiredCognitoSub(),
                user.GetRequiredUsername(),
                user.GetDisplayName(),
                cancellationToken);

            await videoService.DeleteAsync(profile.Id, videoId, cancellationToken);
            return Results.NoContent();
        })
        .WithName("DeleteVideo")
        .WithOpenApi();

        return group;
    }
}
