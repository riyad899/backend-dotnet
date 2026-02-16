using System.Text.Json;

namespace DotnetServer.Core.Services
{
    public interface IImageUploadService
    {
        Task<string> UploadImageAsync(IFormFile image);
    }

    public class ImageUploadService : IImageUploadService
    {
        private readonly string _apiKey;
        private readonly HttpClient _httpClient;
        private readonly ILogger<ImageUploadService> _logger;

        public ImageUploadService(IConfiguration configuration, ILogger<ImageUploadService> logger)
        {
            _apiKey = configuration["ImgBB:ApiKey"] ?? "a46524dfb0974f058ee2f2599b5c6c8f";
            _httpClient = new HttpClient();
            _logger = logger;
        }

        public async Task<string> UploadImageAsync(IFormFile image)
        {
            if (image == null || image.Length == 0)
            {
                throw new ArgumentException("Invalid image file");
            }

            // Validate file type
            var allowedTypes = new[] { "image/jpeg", "image/jpg", "image/png", "image/gif", "image/webp" };
            if (!allowedTypes.Contains(image.ContentType.ToLower()))
            {
                throw new ArgumentException("Invalid file type. Only JPEG, PNG, GIF, and WebP images are allowed.");
            }

            // Validate file size (max 10MB)
            if (image.Length > 10 * 1024 * 1024)
            {
                throw new ArgumentException("File size exceeds 10MB limit");
            }

            try
            {
                using var memoryStream = new MemoryStream();
                await image.CopyToAsync(memoryStream);
                var imageBytes = memoryStream.ToArray();
                var base64Image = Convert.ToBase64String(imageBytes);

                var formContent = new MultipartFormDataContent
                {
                    { new StringContent(_apiKey), "key" },
                    { new StringContent(base64Image), "image" }
                };

                var response = await _httpClient.PostAsync("https://api.imgbb.com/1/upload", formContent);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError($"ImgBB upload failed: {responseBody}");
                    throw new Exception("Failed to upload image to ImgBB");
                }

                _logger.LogInformation($"ImgBB response: {responseBody}");

                var jsonResponse = JsonSerializer.Deserialize<JsonElement>(responseBody);

                // Check if the response has the expected structure
                if (!jsonResponse.TryGetProperty("data", out var dataElement))
                {
                    _logger.LogError($"ImgBB response missing 'data' property: {responseBody}");
                    throw new Exception("Invalid response from ImgBB - missing data property");
                }

                if (!dataElement.TryGetProperty("url", out var urlElement))
                {
                    _logger.LogError($"ImgBB response missing 'url' property: {responseBody}");
                    throw new Exception("Invalid response from ImgBB - missing url property");
                }

                var imageUrl = urlElement.GetString();

                if (string.IsNullOrEmpty(imageUrl))
                {
                    throw new Exception("Failed to get image URL from ImgBB response");
                }

                return imageUrl;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Image upload error: {ex.Message}");
                throw new Exception($"Image upload failed: {ex.Message}");
            }
        }
    }
}
