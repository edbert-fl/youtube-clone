namespace YouTubeClone.Application.Abstractions;

public interface IObjectStorage
{
    Task<PresignedUpload> CreatePresignedPutAsync(
        string objectKey,
        string contentType,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default);

    Task<string> CreatePresignedGetAsync(
        string objectKey,
        TimeSpan expiresIn,
        CancellationToken cancellationToken = default);

    Task<bool> ObjectExistsAsync(string objectKey, CancellationToken cancellationToken = default);

    Task<long?> GetObjectSizeBytesAsync(string objectKey, CancellationToken cancellationToken = default);

    Task DownloadToFileAsync(string objectKey, string destinationPath, CancellationToken cancellationToken = default);

    Task UploadFileAsync(
        string objectKey,
        string sourcePath,
        string contentType,
        CancellationToken cancellationToken = default);

    Task DeleteObjectAsync(string objectKey, CancellationToken cancellationToken = default);
}

public sealed record PresignedUpload(
    string Url,
    IReadOnlyDictionary<string, string> Headers);
