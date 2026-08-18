using Microsoft.Extensions.DependencyInjection;
using YouTubeClone.Application.Users;
using YouTubeClone.Application.Videos;

namespace YouTubeClone.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IVideoService, VideoService>();
        return services;
    }
}
