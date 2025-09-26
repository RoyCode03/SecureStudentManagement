using Azure;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System;
using System.IO;
using System.Threading.Tasks;

namespace SecureStudentManagement.Services
{
    public class BlobStorageService
    {
        private readonly BlobServiceClient _blobServiceClient;
        private readonly BlobContainerClient _containerClient;
        private readonly string _containerName = "student-images";
        private readonly IConfiguration _configuration;

        public BlobStorageService(IConfiguration configuration)
        {
            _configuration = configuration;
            string connectionString = configuration["BlobStorage:ConnectionString"];

            _blobServiceClient = new BlobServiceClient(connectionString);

            // Create the container if it doesn't exist
            _containerClient = _blobServiceClient.GetBlobContainerClient(_containerName);
            _containerClient.CreateIfNotExists(PublicAccessType.None); // Ensure private access only
        }

        // Upload student profile image
        public async Task<string> UploadImageAsync(IFormFile file, string studentId)
        {
            if (file == null || file.Length == 0)
                return null;

            // Validate file type
            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
            {
                throw new ArgumentException("Only JPEG or PNG files are allowed.");
            }

            // Validate file size (e.g., max 5MB)
            if (file.Length > 5 * 1024 * 1024)
            {
                throw new ArgumentException("File size exceeds maximum limit of 5MB.");
            }

            // Create unique blob name using student ID
            string blobName = $"{studentId}{extension}";
            BlobClient blobClient = _containerClient.GetBlobClient(blobName);

            // Delete existing blob if it exists
            await blobClient.DeleteIfExistsAsync();

            // Upload the file
            using (var stream = file.OpenReadStream())
            {
                await blobClient.UploadAsync(stream, new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders
                    {
                        ContentType = file.ContentType
                    }
                });
            }

            // Return the URL with a SAS token for temporary access
            return GenerateSasUrl(blobName);
        }

        // Generate a SAS token URL for secure access to the image
        public string GenerateSasUrl(string blobName)
        {
            BlobClient blobClient = _containerClient.GetBlobClient(blobName);

            // Set the expiry time for SAS token (e.g., 1 hour)
            BlobSasBuilder sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = _containerName,
                BlobName = blobName,
                Resource = "b", // 'b' stands for blob
                ExpiresOn = DateTimeOffset.UtcNow.AddHours(1)
            };

            // Set permissions for the SAS token (read-only)
            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            // Generate SAS token
            string sasToken = sasBuilder.ToSasQueryParameters(
                new StorageSharedKeyCredential(
                    _configuration["BlobStorage:AccountName"],
                    _configuration["BlobStorage:AccountKey"]
                )).ToString();

            // Return the full URL with SAS token
            return $"{blobClient.Uri}?{sasToken}";
        }

        // Get image URL with fresh SAS token
        public string GetImageUrl(string studentId, string extension)
        {
            if (string.IsNullOrEmpty(extension))
            {
                // Try common extensions if not specified
                foreach (var ext in new[] { ".jpg", ".jpeg", ".png" })
                {
                    if (BlobExists(studentId + ext))
                    {
                        return GenerateSasUrl(studentId + ext);
                    }
                }
                return null;
            }

            string blobName = studentId + extension;
            if (!BlobExists(blobName))
            {
                return null;
            }

            return GenerateSasUrl(blobName);
        }

        // Check if blob exists
        private bool BlobExists(string blobName)
        {
            BlobClient blobClient = _containerClient.GetBlobClient(blobName);
            return blobClient.Exists();
        }

        // Delete image blob
        public async Task DeleteImageAsync(string studentId)
        {
            // Try to delete with each possible extension
            foreach (var extension in new[] { ".jpg", ".jpeg", ".png" })
            {
                string blobName = studentId + extension;
                BlobClient blobClient = _containerClient.GetBlobClient(blobName);

                try
                {
                    await blobClient.DeleteIfExistsAsync();
                }
                catch
                {
                    // Ignore errors if blob doesn't exist
                }
            }
        }

        // Resize and optimize image (optional enhancement)
        // Note: This would require additional image processing libraries
        // such as System.Drawing.Common or ImageSharp
        public async Task<byte[]> ResizeImageAsync(IFormFile file, int maxWidth = 800, int maxHeight = 600)
        {
            // This is a placeholder for image resizing functionality
            // In a real implementation, you would:
            // 1. Read the image from the file
            // 2. Resize it while maintaining aspect ratio
            // 3. Return the resized image as a byte array

            // For now, we'll just return the original file bytes
            using (var memoryStream = new MemoryStream())
            {
                await file.CopyToAsync(memoryStream);
                return memoryStream.ToArray();
            }
        }
    }
}
