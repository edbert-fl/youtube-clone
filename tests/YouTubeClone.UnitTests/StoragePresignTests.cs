using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using YouTubeClone.Infrastructure.Options;
using YouTubeClone.Infrastructure.Storage;

namespace YouTubeClone.UnitTests;

public class StoragePresignTests
{
    [Fact]
    public void PresignUsesHttp_WhenPublicUrlIsHttp_IsTrue()
    {
        var options = ComposeLocalStorage();

        S3ClientFactory.PresignUsesHttp(options).Should().BeTrue();
    }

    [Fact]
    public void PresignUsesHttp_WhenPublicUrlIsHttps_IsFalse()
    {
        var options = ComposeLocalStorage();
        options.PublicUrl = "https://cdn.example.com";

        S3ClientFactory.PresignUsesHttp(options).Should().BeFalse();
    }

    [Fact]
    public async Task CreatePresignedPut_ForComposeMinio_UsesHttpLocalhostNotInternalHost()
    {
        var options = ComposeLocalStorage();
        var internalClient = S3ClientFactory.Create(options);
        var storage = new S3ObjectStorage(
            internalClient,
            Options.Create(options),
            NullLogger<S3ObjectStorage>.Instance);

        var presigned = await storage.CreatePresignedPutAsync(
            "uploads/user/video/original.mp4",
            "video/mp4",
            TimeSpan.FromHours(1));

        presigned.Url.Should().StartWith("http://127.0.0.1:9000/");
        presigned.Url.Should().NotContain("https://");
        presigned.Url.Should().NotContain("minio:9000");
        presigned.Url.Should().NotContain("localhost:9000");
        presigned.Headers.Should().ContainKey("Content-Type").WhoseValue.Should().Be("video/mp4");
    }

    private static StorageOptions ComposeLocalStorage() => new()
    {
        BucketName = "ytc-media-local",
        Region = "us-east-1",
        ServiceUrl = "http://minio:9000",
        PublicUrl = "http://127.0.0.1:9000",
        AccessKey = "minioadmin",
        SecretKey = "minioadmin",
        ForcePathStyle = true
    };
}
