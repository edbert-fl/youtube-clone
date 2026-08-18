using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace YouTubeClone.IntegrationTests.Support;

public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Test";
    public const string DefaultUserId = "dev-testuser";
    public const string DefaultUsername = "testuser";
    public const string DefaultDisplayName = "Test User";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-User", out var headerValue))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var username = headerValue.ToString();
        var claims = new[]
        {
            new Claim("sub", $"dev-{username}"),
            new Claim("preferred_username", username),
            new Claim(ClaimTypes.Name, DefaultDisplayName)
        };

        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
