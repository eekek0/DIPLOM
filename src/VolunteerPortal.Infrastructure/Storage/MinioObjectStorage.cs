using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using VolunteerPortal.Infrastructure.Options;

namespace VolunteerPortal.Infrastructure.Storage;

public sealed class MinioObjectStorage : IObjectStorage
{
    private readonly IMinioClient _client;
    private readonly MinioOptions _options;

    public MinioObjectStorage(IMinioClient client, IOptions<MinioOptions> options)
    {
        _client = client;
        _options = options.Value;
    }

    public async Task EnsureBucketAsync(CancellationToken cancellationToken = default)
    {
        var exists = await _client.BucketExistsAsync(
            new BucketExistsArgs().WithBucket(_options.Bucket), cancellationToken).ConfigureAwait(false);
        if (!exists)
        {
            await _client.MakeBucketAsync(
                new MakeBucketArgs().WithBucket(_options.Bucket), cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task PutObjectAsync(string objectKey, Stream content, string contentType,
        CancellationToken cancellationToken = default)
    {
        await _client.PutObjectAsync(
            new PutObjectArgs()
                .WithBucket(_options.Bucket)
                .WithObject(objectKey)
                .WithStreamData(content)
                .WithObjectSize(content.Length)
                .WithContentType(contentType),
            cancellationToken).ConfigureAwait(false);
    }

    public async Task<Stream> GetObjectAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        var ms = new MemoryStream();
        await _client.GetObjectAsync(
            new GetObjectArgs()
                .WithBucket(_options.Bucket)
                .WithObject(objectKey)
                .WithCallbackStream(s => s.CopyTo(ms)),
            cancellationToken).ConfigureAwait(false);
        ms.Position = 0;
        return ms;
    }

    public Task RemoveObjectAsync(string objectKey, CancellationToken cancellationToken = default) =>
        _client.RemoveObjectAsync(
            new RemoveObjectArgs().WithBucket(_options.Bucket).WithObject(objectKey),
            cancellationToken);

    public Task<string> PresignedGetUrlAsync(string objectKey, TimeSpan ttl,
        CancellationToken cancellationToken = default) =>
        _client.PresignedGetObjectAsync(
            new PresignedGetObjectArgs()
                .WithBucket(_options.Bucket)
                .WithObject(objectKey)
                .WithExpiry((int)ttl.TotalSeconds));
}
