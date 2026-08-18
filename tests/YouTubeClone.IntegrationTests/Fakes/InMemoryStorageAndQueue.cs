using System.Collections.Concurrent;
using YouTubeClone.Application.Abstractions;

namespace YouTubeClone.IntegrationTests.Fakes;

public sealed class InMemoryObjectStorage : IObjectStorage
{
    private readonly ConcurrentDictionary<string, byte[]> _objects = new();

    public Task<PresignedUpload> CreatePresignedPutAsync(
        string objectKey,
        string contentType,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default)
    {
        var url = $"http://fake-storage/{objectKey}";
        return Task.FromResult(new PresignedUpload(
            url,
            new Dictionary<string, string> { ["Content-Type"] = contentType }));
    }

    public Task<bool> ObjectExistsAsync(string objectKey, CancellationToken cancellationToken = default) =>
        Task.FromResult(_objects.ContainsKey(objectKey));

    public void PutObject(string objectKey, byte[] content) =>
        _objects[objectKey] = content;
}

public sealed class InMemoryJobQueue : IJobQueue
{
    public List<TranscodeJobMessage> Messages { get; } = [];

    public Task EnqueueTranscodeAsync(TranscodeJobMessage message, CancellationToken cancellationToken = default)
    {
        Messages.Add(message);
        return Task.CompletedTask;
    }
}
