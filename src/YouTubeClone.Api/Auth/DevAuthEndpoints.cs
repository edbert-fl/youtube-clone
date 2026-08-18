using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using YouTubeClone.Infrastructure.Options;

namespace YouTubeClone.Api.Auth;

public static class DevAuthEndpoints
{
    public sealed record DevLoginRequest(string Username, string DisplayName);

    public sealed record DevLoginResponse(string AccessToken, string TokenType, int ExpiresInSeconds);

    public static RouteGroupBuilder MapDevAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");

        group.MapPost("/dev-login", (
            DevLoginRequest request,
            IOptions<DevAuthOptions> devAuthOptions,
            IWebHostEnvironment environment) =>
        {
            if (!environment.IsDevelopment() && !devAuthOptions.Value.Enabled)
            {
                return Results.NotFound();
            }

            if (string.IsNullOrWhiteSpace(request.Username))
            {
                return Results.BadRequest(new { title = "Username is required." });
            }

            var options = devAuthOptions.Value;
            var displayName = string.IsNullOrWhiteSpace(request.DisplayName)
                ? request.Username.Trim()
                : request.DisplayName.Trim();

            var sub = $"dev-{request.Username.Trim().ToLowerInvariant()}";
            var expires = TimeSpan.FromHours(8);
            var token = CreateToken(sub, request.Username.Trim().ToLowerInvariant(), displayName, options, expires);

            return Results.Ok(new DevLoginResponse(token, "Bearer", (int)expires.TotalSeconds));
        })
        .WithName("DevLogin")
        .WithOpenApi();

        return group;
    }

    internal static string CreateToken(
        string sub,
        string username,
        string displayName,
        DevAuthOptions options,
        TimeSpan expires)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, sub),
            new(ClaimsPrincipalExtensions.UsernameClaim, username),
            new(ClaimTypes.Name, displayName)
        };

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            expires: DateTime.UtcNow.Add(expires),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
