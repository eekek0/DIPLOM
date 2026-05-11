namespace VolunteerPortal.Infrastructure.Storage;

public interface IObjectStorage
{
    Task EnsureBucketAsync(CancellationToken cancellationToken = default);
    Task PutObjectAsync(string objectKey, Stream content, string contentType, CancellationToken cancellationToken = default);
    Task<Stream> GetObjectAsync(string objectKey, CancellationToken cancellationToken = default);
    Task RemoveObjectAsync(string objectKey, CancellationToken cancellationToken = default);
    Task<string> PresignedGetUrlAsync(string objectKey, TimeSpan ttl, CancellationToken cancellationToken = default);
}
