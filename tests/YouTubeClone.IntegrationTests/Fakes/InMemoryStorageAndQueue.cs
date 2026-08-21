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

    public Task<string> CreatePresignedGetAsync(
        string objectKey,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default) =>
        Task.FromResult($"http://fake-storage/{objectKey}");

    public Task<bool> ObjectExistsAsync(string objectKey, CancellationToken cancellationToken = default) =>
        Task.FromResult(_objects.ContainsKey(objectKey));

    public Task<long?> GetObjectSizeBytesAsync(string objectKey, CancellationToken cancellationToken = default) =>
        Task.FromResult(_objects.TryGetValue(objectKey, out var bytes) ? (long?)bytes.Length : null);

    public async Task DownloadToFileAsync(string objectKey, string destinationPath, CancellationToken cancellationToken = default)
    {
        if (!_objects.TryGetValue(objectKey, out var bytes))
        {
            throw new InvalidOperationException($"Object '{objectKey}' was not found.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
        await File.WriteAllBytesAsync(destinationPath, bytes, cancellationToken);
    }

    public async Task UploadFileAsync(
        string objectKey,
        string sourcePath,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var bytes = await File.ReadAllBytesAsync(sourcePath, cancellationToken);
        _objects[objectKey] = bytes;
    }

    public void PutObject(string objectKey, byte[] content) =>
        _objects[objectKey] = content;

    public Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        _objects.TryRemove(objectKey, out _);
        return Task.CompletedTask;
    }

    public IReadOnlyDictionary<string, byte[]> Objects => _objects;
}

public sealed class InMemoryJobQueue : IJobQueue
{
    public List<TranscodeJobMessage> Messages { get; } = [];

    public Task EnqueueTranscodeAsync(TranscodeJobMessage message, CancellationToken cancellationToken = default)
    {
        Messages.Add(message);
        return Task.CompletedTask;
    }

    public Task<ReceivedTranscodeJob?> ReceiveTranscodeAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<ReceivedTranscodeJob?>(null);

    public Task DeleteAsync(string receiptHandle, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
