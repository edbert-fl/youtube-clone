using Microsoft.Extensions.DependencyInjection;
using YouTubeClone.Application.Auth;
using YouTubeClone.Application.Channels;
using YouTubeClone.Application.Processing;
using YouTubeClone.Application.Users;
using YouTubeClone.Application.Videos;

namespace YouTubeClone.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IChannelService, ChannelService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IVideoService, VideoService>();
        services.AddScoped<ITranscodeJobHandler, TranscodeJobHandler>();
        return services;
    }
}
