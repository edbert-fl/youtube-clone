namespace YouTubeClone.Application.Abstractions;

public interface IObjectStorage
{
    Task<PresignedUpload> CreatePresignedPutAsync(
        string objectKey,
        string contentType,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default);

    Task<bool> ObjectExistsAsync(string objectKey, CancellationToken cancellationToken = default);
}

public sealed record PresignedUpload(
    string Url,
    IReadOnlyDictionary<string, string> Headers);
