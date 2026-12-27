using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace CustomerSupportPlateform.Infrastructure.Storage;

public class BlobStorage(BlobServiceClient blobServiceClient) : IBlobStorage
{
    private readonly string _containerName = "knowledges";

    public async Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var blobClient = GetBlobClient(storageKey);
        await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);
    }

    public async Task<Stream> DownloadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var content = new MemoryStream();
        await GetBlobClient(storageKey).DownloadToAsync(content, cancellationToken);
        content.Position = 0;
        return content;
    }

    public async Task<Guid> UploadAsync(
        Stream stream,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);

        var containerClient = blobServiceClient.GetBlobContainerClient(_containerName);
        await containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var id = Guid.NewGuid();
        var blobClient = containerClient.GetBlobClient(id.ToString("N"));
        await blobClient.UploadAsync(
            stream,
            new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
            },
            cancellationToken);
        return id;
    }

    private BlobClient GetBlobClient(string storageKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(storageKey);
        return blobServiceClient.GetBlobContainerClient(_containerName).GetBlobClient(storageKey);
    }
}