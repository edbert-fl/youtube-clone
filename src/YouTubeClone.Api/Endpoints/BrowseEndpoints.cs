using System.Security.Claims;
using YouTubeClone.Api.Auth;
using YouTubeClone.Application.Channels;
using YouTubeClone.Application.Users;
using YouTubeClone.Application.Videos;

namespace YouTubeClone.Api.Endpoints;

public static class BrowseEndpoints
{
    public static RouteGroupBuilder MapBrowseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api");

        group.MapGet("/feed", async (
            string? q,
            IVideoService videoService,
            CancellationToken cancellationToken) =>
        {
            var videos = await videoService.ListPublicFeedAsync(q, cancellationToken);
            return Results.Ok(videos);
        })
        .AllowAnonymous()
        .WithName("ListPublicFeed")
        .WithOpenApi();

        group.MapGet("/videos/{videoId:guid}", async (
            Guid videoId,
            ClaimsPrincipal user,
            IUserService userService,
            IVideoService videoService,
            CancellationToken cancellationToken) =>
        {
            var viewerUserId = await TryGetViewerUserIdAsync(user, userService, cancellationToken);
            var response = await videoService.GetVideoForViewerAsync(viewerUserId, videoId, cancellationToken);
            return Results.Ok(response);
        })
        .AllowAnonymous()
        .WithName("GetVideoForViewer")
        .WithOpenApi();

        group.MapGet("/channels/{slug}", async (
            string slug,
            IChannelService channelService,
            CancellationToken cancellationToken) =>
        {
            var channel = await channelService.GetBySlugAsync(slug, cancellationToken);
            return Results.Ok(channel);
        })
        .AllowAnonymous()
        .WithName("GetChannelBySlug")
        .WithOpenApi();

        return group;
    }

    internal static async Task<Guid?> TryGetViewerUserIdAsync(
        ClaimsPrincipal user,
        IUserService userService,
        CancellationToken cancellationToken)
    {
        if (user.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var profile = await userService.GetOrCreateProfileAsync(
            user.GetRequiredCognitoSub(),
            user.GetRequiredUsername(),
            user.GetDisplayName(),
            cancellationToken);

        return profile.Id;
    }
}
