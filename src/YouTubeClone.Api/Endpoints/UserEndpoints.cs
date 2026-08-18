using System.Security.Claims;
using YouTubeClone.Api.Auth;
using YouTubeClone.Application.Users;

namespace YouTubeClone.Api.Endpoints;

public static class UserEndpoints
{
    public static RouteGroupBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api")
            .RequireAuthorization();

        group.MapGet("/me", async (
            ClaimsPrincipal user,
            IUserService userService,
            CancellationToken cancellationToken) =>
        {
            var profile = await userService.GetOrCreateProfileAsync(
                user.GetRequiredCognitoSub(),
                user.GetRequiredUsername(),
                user.GetDisplayName(),
                cancellationToken);

            return Results.Ok(profile);
        })
        .WithName("GetMe")
        .WithOpenApi();

        return group;
    }
}
