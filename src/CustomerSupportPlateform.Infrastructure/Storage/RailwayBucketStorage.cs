using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CustomerSupportPlateform.Infrastructure.Storage;
internal class RailwayBucketStorage : IBlobStorage
{
    private readonly string _bucketName;
    private readonly IAmazonS3 _s3Client;
    private readonly ILogger<RailwayBucketStorage> _logger;
    private const string UploadFolder = "Knowledges";

    public RailwayBucketStorage(IAmazonS3 amazonS3,
        IConfiguration configuration,
        ILogger<RailwayBucketStorage> logger)
    {
        _s3Client = amazonS3;
        _bucketName = configuration["BucketSettings:BucketName"]!;
        _logger = logger;
    }
    public async Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var deleteRequest = new DeleteObjectRequest
            {
                BucketName = _bucketName,
                Key = GetObjectKey(storageKey)
            };
            await _s3Client.DeleteObjectAsync(deleteRequest, cancellationToken);
        }
        catch (AmazonS3Exception ex)
        {
            _logger.LogError(ex, "Error occurred while deleting object from S3");
            throw;
        }
    }
    public async Task<Stream> DownloadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        try
        {
            var getRequest = new GetObjectRequest
            {
                BucketName = _bucketName,
                Key = GetObjectKey(storageKey)
            };

            var response = await _s3Client.GetObjectAsync(getRequest,cancellationToken);
            return response.ResponseStream;

        }catch (AmazonS3Exception ex)
        {
            _logger.LogError(ex, "Error occurred while downloading object from S3");
            throw;
        }
       
    }

    public async Task<Guid> UploadAsync(Stream stream, string contentType, CancellationToken cancellationToken = default)
    {
        try
        {
            var id = Guid.NewGuid();
            var key = GetObjectKey(id.ToString("N"));
            var objectRequest = new PutObjectRequest
            {
                BucketName = _bucketName,
                ContentType = contentType,
                InputStream = stream,
                Key = key
            };

            await _s3Client.PutObjectAsync(objectRequest, cancellationToken);

            return id;
        }
        catch (AmazonS3Exception ex)
        {
            _logger.LogError(ex, "Error occurred while uploading object to S3");
            throw;
        }
        
    }

    private static string GetObjectKey(string storageKey) => $"{UploadFolder}/{storageKey}";
}



