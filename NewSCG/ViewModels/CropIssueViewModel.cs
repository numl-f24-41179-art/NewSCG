using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace NewSCG.ViewModels
{
    /// <summary>
    /// ViewModel for the Crop/UploadIssue view.
    /// Collects the crop image and optional context from the user,
    /// then passes it to ImageRecognitionService for AI analysis.
    /// </summary>
    public class CropIssueViewModel
    {
        // ── Image Upload ─────────────────────────────────────────────────────

        [Required(ErrorMessage = "Please upload a crop image.")]
        [Display(Name = "Crop Image")]
        public IFormFile? ImageFile { get; set; }

        // ── Optional Context ─────────────────────────────────────────────────

        [Display(Name = "Crop Type")]
        [StringLength(100)]
        public string? CropName { get; set; }

        [Display(Name = "Region / Location")]
        [StringLength(150)]
        public string? Region { get; set; }

        [Display(Name = "Describe the Issue (optional)")]
        [StringLength(1000)]
        [DataType(DataType.MultilineText)]
        public string? IssueDescription { get; set; }

        [Display(Name = "When did you first notice this?")]
        [DataType(DataType.Date)]
        public DateTime? ObservedDate { get; set; }

        // ── Validation Helpers ───────────────────────────────────────────────

        /// <summary>
        /// Validates the uploaded file is a supported image type
        /// and within the size limit. Called manually in the controller.
        /// </summary>
        public (bool IsValid, string ErrorMessage) ValidateImage()
        {
            if (ImageFile == null || ImageFile.Length == 0)
                return (false, "Please select an image file.");

            // Check file size — max 10 MB
            const long maxSizeBytes = 10 * 1024 * 1024;
            if (ImageFile.Length > maxSizeBytes)
                return (false, "Image size must not exceed 10 MB.");

            // Check allowed extensions
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            var extension = Path.GetExtension(ImageFile.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
                return (false, "Only JPG, PNG, and WEBP images are supported.");

            // Check MIME type
            var allowedMimeTypes = new[]
            {
                "image/jpeg", "image/png", "image/webp"
            };

            if (!allowedMimeTypes.Contains(ImageFile.ContentType.ToLowerInvariant()))
                return (false, "Invalid image format. Please upload a valid image.");

            return (true, string.Empty);
        }
    }
}