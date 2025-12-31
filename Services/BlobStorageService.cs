using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using Azure.Storage;

namespace AzureAppServicePOC.Services;

public interface IBlobStorageService
{
    Task<string> UploadFileAsync(IFormFile file, string containerName);
}

public class BlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly StorageSharedKeyCredential _storageSharedKeyCredential;
    private readonly string _accountName;

    public BlobStorageService(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("AzureBlobStorage");
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("Azure Blob Storage connection string is not configured.");
        }

        _blobServiceClient = new BlobServiceClient(connectionString);

        // Parse connection string to extract account name and key for SAS token generation
        var connectionStringParts = connectionString.Split(';');
        string? accountName = null;
        string? accountKey = null;

        foreach (var part in connectionStringParts)
        {
            var keyValue = part.Split('=', 2);
            if (keyValue.Length == 2)
            {
                var key = keyValue[0].Trim();
                var value = keyValue[1].Trim();

                if (key.Equals("AccountName", StringComparison.OrdinalIgnoreCase))
                {
                    accountName = value;
                }
                else if (key.Equals("AccountKey", StringComparison.OrdinalIgnoreCase))
                {
                    accountKey = value;
                }
            }
        }

        if (string.IsNullOrEmpty(accountName) || string.IsNullOrEmpty(accountKey))
        {
            throw new InvalidOperationException("Unable to extract AccountName or AccountKey from connection string.");
        }

        _accountName = accountName;
        _storageSharedKeyCredential = new StorageSharedKeyCredential(accountName, accountKey);
    }

    public async Task<string> UploadFileAsync(IFormFile file, string containerName)
    {
        if (file == null || file.Length == 0)
        {
            throw new ArgumentException("File is null or empty.", nameof(file));
        }

        // Get container client (assumes container already exists in Azure Portal)
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);

        // Generate unique blob name
        var fileName = $"{Guid.NewGuid()}_{file.FileName}";
        var blobClient = containerClient.GetBlobClient(fileName);

        // Upload file to private container
        await using var stream = file.OpenReadStream();
        await blobClient.UploadAsync(stream, overwrite: true);

        // Generate SAS URL with read permission, 15 minutes expiry
        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = containerName,
            BlobName = fileName,
            Resource = "b", // 'b' for blob
            StartsOn = DateTimeOffset.UtcNow.AddMinutes(-1), // Allow 1 minute clock skew
            ExpiresOn = DateTimeOffset.UtcNow.AddMinutes(15) // 15 minutes expiry
        };

        sasBuilder.SetPermissions(BlobSasPermissions.Read);

        var sasToken = sasBuilder.ToSasQueryParameters(_storageSharedKeyCredential).ToString();
        var sasUrl = $"{blobClient.Uri}?{sasToken}";

        return sasUrl;
    }
}

