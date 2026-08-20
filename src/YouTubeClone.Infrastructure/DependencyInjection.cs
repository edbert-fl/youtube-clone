using Amazon.S3;
using Amazon.SQS;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Application.Processing;
using YouTubeClone.Infrastructure.Options;
using YouTubeClone.Infrastructure.Persistence;
using YouTubeClone.Infrastructure.Persistence.Repositories;
using YouTubeClone.Infrastructure.Processing;
using YouTubeClone.Infrastructure.Queues;
using YouTubeClone.Infrastructure.Security;
using YouTubeClone.Infrastructure.Storage;

namespace YouTubeClone.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is not configured.");

        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.Configure<StorageOptions>(configuration.GetSection(StorageOptions.SectionName));
        services.Configure<QueueOptions>(configuration.GetSection(QueueOptions.SectionName));
        services.Configure<CognitoOptions>(configuration.GetSection(CognitoOptions.SectionName));
        services.Configure<DevAuthOptions>(configuration.GetSection(DevAuthOptions.SectionName));

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IVideoRepository, VideoRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IAmazonS3>(sp =>
            S3ClientFactory.Create(sp.GetRequiredService<IOptions<StorageOptions>>().Value));
        services.AddSingleton<IAmazonSQS>(sp =>
            SqsClientFactory.Create(sp.GetRequiredService<IOptions<QueueOptions>>().Value));
        services.AddSingleton<IObjectStorage, S3ObjectStorage>();
        services.AddSingleton<IJobQueue, SqsJobQueue>();
        services.AddSingleton<IVideoProcessor, FfmpegVideoProcessor>();

        return services;
    }
}
