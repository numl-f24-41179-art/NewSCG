using Microsoft.AspNetCore.Http;

namespace NewSCG.AI.Helpers
{
    /// <summary>
    /// Static utility class for all image file operations in NewSCG.
    /// Used by ImageRecognitionService and CropController.
    /// Handles validation, saving, deleting, and path resolution.
    /// </summary>
    public static class ImageHelper
    {
        // ── Allowed file types ───────────────────────────────────────────────
        private static readonly string[] AllowedExtensions =
            { ".jpg", ".jpeg", ".png", ".webp" };

        private static readonly string[] AllowedMimeTypes =
            { "image/jpeg", "image/png", "image/webp" };

        // ── Size limit: 10 MB ────────────────────────────────────────────────
        private const long MaxFileSizeBytes = 10 * 1024 * 1024;

        // ────────────────────────────────────────────────────────────────────
        // VALIDATION
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Validates that the uploaded file is a supported image type
        /// and within the allowed size limit.
        /// Returns (true, "") on success or (false, errorMessage) on failure.
        /// </summary>
        public static (bool IsValid, string ErrorMessage) ValidateImage(IFormFile? file)
        {
            if (file == null || file.Length == 0)
                return (false, "No image file was provided.");

            if (file.Length > MaxFileSizeBytes)
                return (false, $"Image size exceeds the 10 MB limit. " +
                               $"Your file is {GetFileSizeMb(file.Length):F1} MB.");

            var extension = GetExtension(file.FileName);

            if (!AllowedExtensions.Contains(extension))
                return (false, $"File type '{extension}' is not supported. " +
                               $"Please upload a JPG, PNG, or WEBP image.");

            var mimeType = file.ContentType.ToLowerInvariant();

            if (!AllowedMimeTypes.Contains(mimeType))
                return (false, "Invalid image format. " +
                               "Please upload a valid JPG, PNG, or WEBP image.");

            return (true, string.Empty);
        }

        /// <summary>
        /// Validates an image by its file path on disk.
        /// Checks existence and extension only (no MIME check for server files).
        /// </summary>
        public static (bool IsValid, string ErrorMessage) ValidateImagePath(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
                return (false, "Image path cannot be empty.");

            if (!File.Exists(imagePath))
                return (false, $"Image file not found at path: {imagePath}");

            var extension = GetExtension(imagePath);

            if (!AllowedExtensions.Contains(extension))
                return (false, $"File type '{extension}' is not a supported image format.");

            return (true, string.Empty);
        }

        // ────────────────────────────────────────────────────────────────────
        // SAVING
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Saves an uploaded IFormFile to the specified folder under wwwroot.
        /// Returns the relative web path (e.g. /uploads/crops/abc123.jpg).
        /// Throws InvalidOperationException if validation fails.
        /// </summary>
        public static async Task<string> SaveImageAsync(
            IFormFile file,
            string webRootPath,
            string subFolder = "uploads/crops")
        {
            var (isValid, errorMessage) = ValidateImage(file);

            if (!isValid)
                throw new InvalidOperationException(errorMessage);

            // Ensure the target directory exists
            var targetFolder = Path.Combine(webRootPath, subFolder);
            Directory.CreateDirectory(targetFolder);

            // Build a unique file name to prevent collisions
            var uniqueFileName = GenerateUniqueFileName(file.FileName);
            var fullPath = Path.Combine(targetFolder, uniqueFileName);

            // Write file to disk
            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            // Return relative path for storage in UserReport.ImagePath
            return $"/{subFolder}/{uniqueFileName}";
        }

        /// <summary>
        /// Saves raw image bytes to the specified folder under wwwroot.
        /// Returns the relative web path.
        /// </summary>
        public static async Task<string> SaveImageBytesAsync(
            byte[] imageBytes,
            string originalFileName,
            string webRootPath,
            string subFolder = "uploads/crops")
        {
            if (imageBytes == null || imageBytes.Length == 0)
                throw new ArgumentException("Image bytes cannot be empty.");

            var targetFolder = Path.Combine(webRootPath, subFolder);
            Directory.CreateDirectory(targetFolder);

            var uniqueFileName = GenerateUniqueFileName(originalFileName);
            var fullPath = Path.Combine(targetFolder, uniqueFileName);

            await File.WriteAllBytesAsync(fullPath, imageBytes);

            return $"/{subFolder}/{uniqueFileName}";
        }

        // ────────────────────────────────────────────────────────────────────
        // DELETION
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Deletes an image file from disk using its relative web path.
        /// Silently ignores missing files — no exception thrown.
        /// </summary>
        public static void DeleteImage(string? relativeImagePath, string webRootPath)
        {
            if (string.IsNullOrWhiteSpace(relativeImagePath))
                return;

            var fullPath = ResolveFullPath(relativeImagePath, webRootPath);

            if (File.Exists(fullPath))
                File.Delete(fullPath);
        }

        /// <summary>
        /// Deletes multiple images at once.
        /// Useful when cleaning up a user's report history.
        /// </summary>
        public static void DeleteImages(
            IEnumerable<string?> relativeImagePaths,
            string webRootPath)
        {
            foreach (var path in relativeImagePaths)
                DeleteImage(path, webRootPath);
        }

        // ────────────────────────────────────────────────────────────────────
        // PATH RESOLUTION
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Converts a relative web path (e.g. /uploads/crops/x.jpg)
        /// to the full absolute path on disk.
        /// </summary>
        public static string ResolveFullPath(string relativeWebPath, string webRootPath)
        {
            // Strip leading slash before combining with webRootPath
            var cleanPath = relativeWebPath.TrimStart('/', '\\');
            return Path.Combine(webRootPath, cleanPath);
        }

        /// <summary>
        /// Returns true if the image file physically exists on disk.
        /// </summary>
        public static bool ImageExists(string? relativeWebPath, string webRootPath)
        {
            if (string.IsNullOrWhiteSpace(relativeWebPath))
                return false;

            var fullPath = ResolveFullPath(relativeWebPath, webRootPath);
            return File.Exists(fullPath);
        }

        // ────────────────────────────────────────────────────────────────────
        // FILE NAME UTILITIES
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Generates a unique file name by prepending a GUID.
        /// e.g. "my photo.jpg" → "3f2a1b4c_myphoto.jpg"
        /// </summary>
        public static string GenerateUniqueFileName(string originalFileName)
        {
            var extension = GetExtension(originalFileName);

            // Sanitize original name — remove spaces and special characters
            var sanitizedName = Path.GetFileNameWithoutExtension(originalFileName)
                .Replace(" ", "_")
                .Replace("..", "");

            var guid = Guid.NewGuid().ToString("N")[..8]; // 8-char short GUID

            return $"{guid}_{sanitizedName}{extension}";
        }

        /// <summary>
        /// Returns the lowercase file extension including the dot.
        /// e.g. "Photo.JPG" → ".jpg"
        /// </summary>
        public static string GetExtension(string fileName)
        {
            return Path.GetExtension(fileName).ToLowerInvariant();
        }

        /// <summary>
        /// Converts bytes to megabytes for display in error messages.
        /// </summary>
        public static double GetFileSizeMb(long bytes)
        {
            return bytes / (1024.0 * 1024.0);
        }

        /// <summary>
        /// Returns a formatted file size string e.g. "2.4 MB" or "340 KB".
        /// </summary>
        public static string GetFileSizeDisplay(long bytes)
        {
            if (bytes >= 1024 * 1024)
                return $"{GetFileSizeMb(bytes):F1} MB";

            if (bytes >= 1024)
                return $"{bytes / 1024.0:F0} KB";

            return $"{bytes} bytes";
        }

        // ────────────────────────────────────────────────────────────────────
        // IMAGE READING
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Reads an image from disk and returns it as a Base64 string.
        /// Useful for embedding images directly in API responses or emails.
        /// </summary>
        public static async Task<string> ToBase64Async(string fullImagePath)
        {
            if (!File.Exists(fullImagePath))
                throw new FileNotFoundException(
                    $"Image not found: {fullImagePath}");

            var bytes = await File.ReadAllBytesAsync(fullImagePath);
            return Convert.ToBase64String(bytes);
        }

        /// <summary>
        /// Reads an IFormFile into a byte array.
        /// Used when passing image bytes to the Python API bridge.
        /// </summary>
        public static async Task<byte[]> ToBytesAsync(IFormFile file)
        {
            await using var memoryStream = new MemoryStream();
            await file.CopyToAsync(memoryStream);
            return memoryStream.ToArray();
        }
    }
}