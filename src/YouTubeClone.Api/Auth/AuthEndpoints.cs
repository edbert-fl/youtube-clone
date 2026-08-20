using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using YouTubeClone.Application.Auth;
using YouTubeClone.Infrastructure.Options;

namespace YouTubeClone.Api.Auth;

public static class AuthEndpoints
{
    public sealed record LoginRequest(string Username, string Password);

    public sealed record RegisterRequest(string Username, string DisplayName, string Password);

    public sealed record AuthResponse(string AccessToken, string TokenType, int ExpiresInSeconds);

    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");

        group.MapPost("/register", async (
            RegisterRequest request,
            IAuthService authService,
            IOptions<CognitoOptions> cognitoOptions,
            IOptions<DevAuthOptions> devAuthOptions,
            CancellationToken cancellationToken) =>
        {
            if (cognitoOptions.Value.Enabled)
            {
                return Results.NotFound();
            }

            var user = await authService.RegisterAsync(
                request.Username,
                request.DisplayName,
                request.Password,
                cancellationToken);

            return Results.Ok(IssueToken(user, devAuthOptions.Value));
        })
        .WithName("Register")
        .WithOpenApi();

        group.MapPost("/login", async (
            LoginRequest request,
            IAuthService authService,
            IOptions<CognitoOptions> cognitoOptions,
            IOptions<DevAuthOptions> devAuthOptions,
            CancellationToken cancellationToken) =>
        {
            if (cognitoOptions.Value.Enabled)
            {
                return Results.NotFound();
            }

            var user = await authService.LoginAsync(request.Username, request.Password, cancellationToken);
            return Results.Ok(IssueToken(user, devAuthOptions.Value));
        })
        .WithName("Login")
        .WithOpenApi();

        return group;
    }

    private static AuthResponse IssueToken(AuthenticatedUserDto user, DevAuthOptions options)
    {
        var expires = TimeSpan.FromHours(8);
        var token = CreateToken(user.Subject, user.Username, user.DisplayName, options, expires);
        return new AuthResponse(token, "Bearer", (int)expires.TotalSeconds);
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
