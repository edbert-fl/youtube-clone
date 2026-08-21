using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using YouTubeClone.Application.Abstractions;
using YouTubeClone.Infrastructure.Options;

namespace YouTubeClone.Infrastructure.Storage;

public sealed class S3ObjectStorage : IObjectStorage
{
    private readonly IAmazonS3 _s3;
    private readonly IAmazonS3 _presignS3;
    private readonly StorageOptions _options;
    private readonly ILogger<S3ObjectStorage> _logger;

    public S3ObjectStorage(
        IAmazonS3 s3,
        IOptions<StorageOptions> options,
        ILogger<S3ObjectStorage> logger)
    {
        _s3 = s3;
        _options = options.Value;
        _logger = logger;
        _presignS3 = S3ClientFactory.CreateForPresign(_options, s3);
    }

    public async Task<PresignedUpload> CreatePresignedPutAsync(
        string objectKey,
        string contentType,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _options.BucketName,
            Key = objectKey,
            Verb = HttpVerb.PUT,
            Expires = DateTime.UtcNow.Add(expiresIn),
            ContentType = contentType,
            Protocol = S3ClientFactory.PresignUsesHttp(_options) ? Protocol.HTTP : Protocol.HTTPS
        };

        var url = await _presignS3.GetPreSignedURLAsync(request);

        _logger.LogInformation("Created presigned PUT for {ObjectKey} at {UploadHost}", objectKey, new Uri(url).Host);

        return new PresignedUpload(
            url,
            new Dictionary<string, string> { ["Content-Type"] = contentType });
    }

    public async Task<string> CreatePresignedGetAsync(
        string objectKey,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _options.BucketName,
            Key = objectKey,
            Verb = HttpVerb.GET,
            Expires = DateTime.UtcNow.Add(expiresIn),
            Protocol = S3ClientFactory.PresignUsesHttp(_options) ? Protocol.HTTP : Protocol.HTTPS
        };

        return await _presignS3.GetPreSignedURLAsync(request);
    }

    public async Task<bool> ObjectExistsAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            await _s3.GetObjectMetadataAsync(_options.BucketName, objectKey, cancellationToken);
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    public async Task<long?> GetObjectSizeBytesAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var metadata = await _s3.GetObjectMetadataAsync(_options.BucketName, objectKey, cancellationToken);
            return metadata.ContentLength;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task DownloadToFileAsync(string objectKey, string destinationPath, CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        using var response = await _s3.GetObjectAsync(_options.BucketName, objectKey, cancellationToken);
        await response.WriteResponseStreamToFileAsync(destinationPath, false, cancellationToken);
    }

    public async Task UploadFileAsync(
        string objectKey,
        string sourcePath,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var request = new PutObjectRequest
        {
            BucketName = _options.BucketName,
            Key = objectKey,
            FilePath = sourcePath,
            ContentType = contentType
        };

        await _s3.PutObjectAsync(request, cancellationToken);
        _logger.LogInformation("Uploaded {ObjectKey}", objectKey);
    }

    public async Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        try
        {
            await _s3.DeleteObjectAsync(_options.BucketName, objectKey, cancellationToken);
            _logger.LogInformation("Deleted {ObjectKey}", objectKey);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            _logger.LogDebug("Object {ObjectKey} was already absent", objectKey);
        }
    }
}

public static class S3ClientFactory
{
    public static IAmazonS3 Create(StorageOptions options, string? serviceUrl = null)
    {
        var endpoint = serviceUrl ?? options.ServiceUrl;
        var credentials = new BasicAWSCredentials(options.AccessKey, options.SecretKey);
        var config = new AmazonS3Config
        {
            ForcePathStyle = options.ForcePathStyle,
            AuthenticationRegion = options.Region
        };

        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            config.ServiceURL = endpoint;
            config.UseHttp = endpoint.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            config.RegionEndpoint = RegionEndpoint.GetBySystemName(options.Region);
        }

        return new AmazonS3Client(credentials, config);
    }

    public static IAmazonS3 CreateForPresign(StorageOptions options, IAmazonS3 internalClient)
    {
        if (string.IsNullOrWhiteSpace(options.PublicUrl)
            || string.Equals(options.PublicUrl, options.ServiceUrl, StringComparison.OrdinalIgnoreCase))
        {
            return internalClient;
        }

        return Create(options, options.PublicUrl);
    }

    public static bool PresignUsesHttp(StorageOptions options)
    {
        var endpoint = string.IsNullOrWhiteSpace(options.PublicUrl) ? options.ServiceUrl : options.PublicUrl;
        return endpoint is not null && endpoint.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
    }
}
