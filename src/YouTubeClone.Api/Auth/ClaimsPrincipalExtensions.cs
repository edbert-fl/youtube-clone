using System.Security.Claims;

namespace YouTubeClone.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    public const string CognitoSubClaim = "sub";
    public const string UsernameClaim = "preferred_username";

    public static string GetRequiredCognitoSub(this ClaimsPrincipal user) =>
        user.FindFirstValue(CognitoSubClaim)
        ?? user.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new UnauthorizedAccessException("Missing subject claim.");

    public static string GetRequiredUsername(this ClaimsPrincipal user) =>
        user.FindFirstValue(UsernameClaim)
        ?? user.FindFirstValue(ClaimTypes.Name)
        ?? throw new UnauthorizedAccessException("Missing username claim.");

    public static string GetDisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.Name)
        ?? user.FindFirstValue(UsernameClaim)
        ?? "User";
}
