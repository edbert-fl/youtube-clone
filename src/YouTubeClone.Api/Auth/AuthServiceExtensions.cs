using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using YouTubeClone.Infrastructure.Options;

namespace YouTubeClone.Api.Auth;

public static class AuthServiceExtensions
{
    public static IServiceCollection AddApiAuth(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var cognito = configuration.GetSection(CognitoOptions.SectionName).Get<CognitoOptions>() ?? new CognitoOptions();
        var devAuth = configuration.GetSection(DevAuthOptions.SectionName).Get<DevAuthOptions>() ?? new DevAuthOptions();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Keep JWT claim names as issued (sub, preferred_username). The default
                // inbound map rewrites sub → NameIdentifier, which broke /api/videos.
                options.MapInboundClaims = false;

                if (cognito.Enabled)
                {
                    options.Authority = $"https://cognito-idp.{cognito.Region}.amazonaws.com/{cognito.UserPoolId}";
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = $"https://cognito-idp.{cognito.Region}.amazonaws.com/{cognito.UserPoolId}",
                        ValidateAudience = true,
                        ValidAudience = cognito.ClientId,
                        ValidateLifetime = true
                    };
                }
                else
                {
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = devAuth.Issuer,
                        ValidateAudience = true,
                        ValidAudience = devAuth.Audience,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(devAuth.SigningKey))
                    };
                }
            });

        services.AddAuthorization();

        return services;
    }
}
