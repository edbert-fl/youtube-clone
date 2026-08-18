using System.Text.Json;
using Amazon;
using Amazon.Runtime;
using Amazon.SQS;
using Amazon.SQS.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Infrastructure.Options;

namespace YouTubeClone.Infrastructure.Queues;

public sealed class SqsJobQueue(
    IAmazonSQS sqs,
    IOptions<QueueOptions> options,
    ILogger<SqsJobQueue> logger) : IJobQueue
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly QueueOptions _options = options.Value;

    public async Task EnqueueTranscodeAsync(
        TranscodeJobMessage message,
        CancellationToken cancellationToken = default)
    {
        var body = JsonSerializer.Serialize(new
        {
            videoId = message.VideoId,
            originalS3Key = message.OriginalS3Key,
            requestedAt = message.RequestedAt
        }, JsonOptions);

        await sqs.SendMessageAsync(new SendMessageRequest
        {
            QueueUrl = _options.TranscodeQueueUrl,
            MessageBody = body
        }, cancellationToken);

        logger.LogInformation("Enqueued transcode job for video {VideoId}", message.VideoId);
    }
}

public static class SqsClientFactory
{
    public static IAmazonSQS Create(QueueOptions options)
    {
        var credentials = new BasicAWSCredentials(options.AccessKey, options.SecretKey);
        var config = new AmazonSQSConfig
        {
            AuthenticationRegion = options.Region
        };

        if (!string.IsNullOrWhiteSpace(options.ServiceUrl))
        {
            config.ServiceURL = options.ServiceUrl;
        }
        else
        {
            config.RegionEndpoint = RegionEndpoint.GetBySystemName(options.Region);
        }

        return new AmazonSQSClient(credentials, config);
    }
}
