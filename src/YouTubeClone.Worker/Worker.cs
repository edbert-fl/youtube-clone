using YouTubeClone.Application.Abstractions;
using YouTubeClone.Application.Processing;
using Microsoft.Extensions.DependencyInjection;

namespace YouTubeClone.Worker;

public class Worker(
    IServiceScopeFactory scopeFactory,
    IJobQueue jobQueue,
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Transcode worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var job = await jobQueue.ReceiveTranscodeAsync(stoppingToken);
                if (job is null)
                {
                    continue;
                }

                logger.LogInformation(
                    "Received transcode job for video {VideoId} (attempt {ReceiveCount})",
                    job.Message.VideoId,
                    job.ReceiveCount);

                using var scope = scopeFactory.CreateScope();
                var handler = scope.ServiceProvider.GetRequiredService<ITranscodeJobHandler>();

                try
                {
                    await handler.HandleAsync(job, stoppingToken);
                    await jobQueue.DeleteAsync(job.ReceiptHandle, stoppingToken);
                    logger.LogInformation("Finished transcode job for video {VideoId}", job.Message.VideoId);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Transcode job failed for video {VideoId}", job.Message.VideoId);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Worker loop error");
                await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
            }
        }
    }
}
