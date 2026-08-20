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

    public async Task<ReceivedTranscodeJob?> ReceiveTranscodeAsync(CancellationToken cancellationToken = default)
    {
        var response = await sqs.ReceiveMessageAsync(new ReceiveMessageRequest
        {
            QueueUrl = _options.TranscodeQueueUrl,
            MaxNumberOfMessages = 1,
            WaitTimeSeconds = 10,
            VisibilityTimeout = 600,
            MessageSystemAttributeNames = [MessageSystemAttributeName.ApproximateReceiveCount]
        }, cancellationToken);

        var sqsMessage = response.Messages?.FirstOrDefault();
        if (sqsMessage is null)
        {
            return null;
        }

        var payload = JsonSerializer.Deserialize<TranscodeJobMessage>(sqsMessage.Body, JsonOptions)
            ?? throw new InvalidOperationException("Transcode queue message body was empty.");

        var receiveCount = 1;
        if (sqsMessage.Attributes.TryGetValue("ApproximateReceiveCount", out var countText)
            && int.TryParse(countText, out var parsed))
        {
            receiveCount = parsed;
        }

        return new ReceivedTranscodeJob(payload, sqsMessage.ReceiptHandle, receiveCount);
    }

    public async Task DeleteAsync(string receiptHandle, CancellationToken cancellationToken = default)
    {
        await sqs.DeleteMessageAsync(_options.TranscodeQueueUrl, receiptHandle, cancellationToken);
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
