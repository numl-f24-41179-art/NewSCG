using Microsoft.Extensions.Options;
using NewSCG.AI.Config;
using NewSCG.AI.DTOs;
using NewSCG.Services.AI;
using System.Net.Http.Json;

namespace NewSCG.Services
{
    /// <summary>
    /// Orchestrates the full crop image recognition
    /// pipeline including validation, preprocessing,
    /// ONNX inference, and confidence checking.
    /// </summary>
    public class ImageRecognitionService
        : IImageRecognitionService
    {
        private readonly IImagePreprocessingService
            _preprocessing;
        private readonly IInferenceService _inference;
        private readonly IHttpClientFactory
            _httpClientFactory;
        private readonly AISettings _aiSettings;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<ImageRecognitionService>
            _logger;

        // ── Keywords that MUST appear in a valid
        //    crop disease label ──────────────────────────
        private static readonly HashSet<string>
            ValidCropKeywords = new(
                StringComparer.OrdinalIgnoreCase)
        {
            "tomato", "wheat", "corn", "potato",
            "rice", "grape", "pepper", "apple",
            "maize", "healthy", "rust", "blight",
            "spot", "mold", "mites", "virus",
            "smut", "hispa", "blast", "scab",
            "not_a_plant"
        };

        // ── Minimum confidence threshold ──────────────
        // Below 70% → reject and ask for better photo
        private const float MinConfidenceThreshold
            = 0.70f;

        // ── Ambiguity threshold ───────────────────────
        // If gap between top-2 scores < 10%
        // the model is confused
        private const float AmbiguityThreshold = 0.10f;

        // ═════════════════════════════════════════════
        // CONSTRUCTOR
        // ═════════════════════════════════════════════

        public ImageRecognitionService(
            IImagePreprocessingService preprocessing,
            IInferenceService inference,
            IHttpClientFactory httpClientFactory,
            IOptions<AISettings> aiSettings,
            IWebHostEnvironment environment,
            ILogger<ImageRecognitionService> logger)
        {
            _preprocessing = preprocessing;
            _inference = inference;
            _httpClientFactory = httpClientFactory;
            _aiSettings = aiSettings.Value;
            _environment = environment;
            _logger = logger;
        }

        // ═════════════════════════════════════════════
        // PUBLIC: Analyze from uploaded IFormFile
        // ═════════════════════════════════════════════

        /// <inheritdoc />
        public async Task<PredictionResponse>
            AnalyzeCropImageAsync(IFormFile imageFile)
        {
            if (imageFile == null
                || imageFile.Length == 0)
                return PredictionResponse.Failure(
                    "No image file provided.");

            try
            {
                // Step 1 — Validate file type & size
                var typeCheck =
                    ValidateFileType(imageFile);
                if (!typeCheck.IsValid)
                    return PredictionResponse.Failure(
                        typeCheck.ErrorMessage);

                // Step 2 — Save image to disk
                var savedPath =
                    await SaveImageAsync(imageFile);

                // Step 3 — Run AI inference
                var response = _aiSettings.UseOnnxDirect
                    ? await RunOnnxPipelineAsync(
                        savedPath)
                    : await RunPythonApiPipelineAsync(
                        imageFile, savedPath);

                // Step 4 — Validate confidence
                var validated =
                    ApplyConfidenceValidation(response);

                validated.ImagePath = savedPath;
                return validated;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Image analysis failed: {File}",
                    imageFile.FileName);

                return PredictionResponse.Failure(
                    "Analysis failed. Please try again.");
            }
        }

        // ═════════════════════════════════════════════
        // PUBLIC: Analyze from saved file path
        // ═════════════════════════════════════════════

        /// <inheritdoc />
        public async Task<PredictionResponse>
            AnalyzeCropImageFromPathAsync(
                string imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
                return PredictionResponse.Failure(
                    "Image path cannot be empty.");

            try
            {
                // Resolve full disk path
                var fullPath = imagePath.StartsWith('/')
                    ? System.IO.Path.Combine(
                        _environment.WebRootPath,
                        imagePath.TrimStart('/'))
                    : imagePath;

                if (!System.IO.File.Exists(fullPath))
                    return PredictionResponse.Failure(
                        $"Image not found: {imagePath}");

                // Run ONNX pipeline directly from path
                var response =
                    await RunOnnxPipelineAsync(imagePath);

                // Apply same validation checks
                var validated =
                    ApplyConfidenceValidation(response);

                validated.ImagePath = imagePath;
                return validated;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Path analysis failed: {Path}",
                    imagePath);

                return PredictionResponse.Failure(
                    "Analysis failed. Please try again.");
            }
        }

        // ═════════════════════════════════════════════
        // PRIVATE: File Type Validation
        // ═════════════════════════════════════════════

        private (bool IsValid, string ErrorMessage)
            ValidateFileType(IFormFile file)
        {
            var allowed = new[]
            {
                "image/jpeg",
                "image/jpg",
                "image/png",
                "image/webp"
            };

            if (!allowed.Contains(
                file.ContentType.ToLower()))
                return (false,
                    "Only JPG, PNG, and WEBP "
                  + "images are supported.");

            if (file.Length > 10L * 1024 * 1024)
                return (false,
                    "Image must be smaller "
                  + "than 10 MB.");

            return (true, string.Empty);
        }

        // ═════════════════════════════════════════════
        // PRIVATE: Confidence Validation
        // Core fix for wrong predictions
        // ═════════════════════════════════════════════

        private PredictionResponse
            ApplyConfidenceValidation(
                PredictionResponse response)
        {
            if (!response.IsSuccess)
                return response;

            var label = response.PredictedLabel
                .ToLowerInvariant();
            var conf = response.Confidence;

            _logger.LogInformation(
                "Raw prediction → Label: {Label} "
              + "| Confidence: {Conf:P2}",
                label, conf);

            // ── Rejection class check ─────────────────
            // If retrained model explicitly says
            // "not_a_plant" → reject immediately
            if (label.Equals(
                "not_a_plant",
                StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning(
                    "Model classified image as "
                  + "not_a_plant ({Conf:P1})", conf);

                return PredictionResponse.Failure(
                    "The uploaded image does not appear "
                  + "to be a crop plant or leaf. "
                  + "Please upload a clear, close-up "
                  + "photo of the affected plant part.");
            }

            // ── Check 1: Minimum confidence ───────────
            if (conf < MinConfidenceThreshold)
            {
                _logger.LogWarning(
                    "Prediction rejected — confidence "
                  + "{Conf:P1} below threshold {Min:P1}",
                    conf, MinConfidenceThreshold);

                return PredictionResponse.Failure(
                    $"The AI could not confidently "
                  + $"identify a crop disease. "
                  + $"Confidence was only "
                  + $"{conf * 100:F0}% (minimum: 70%). "
                  + $"Please upload a clear, well-lit, "
                  + $"close-up photo of the affected "
                  + $"crop leaf only.");
            }

            // ── Check 2: Ambiguity check ──────────────
            // Top-2 scores too close = model confused
            if (response.AllScores?.Count >= 2)
            {
                var sorted = response.AllScores
                    .OrderByDescending(x => x.Value)
                    .Take(2)
                    .ToList();

                double gap = sorted[0].Value
                           - sorted[1].Value;

                if (gap < AmbiguityThreshold
                    && conf < 0.85f)
                {
                    _logger.LogWarning(
                        "Ambiguous prediction — "
                      + "top-2 gap: {Gap:P1}", gap);

                    return PredictionResponse.Failure(
                        "The AI model could not make a "
                      + "clear determination. The image "
                      + "may not be a crop leaf, or the "
                      + "photo quality is too low. "
                      + "Please upload a clear, "
                      + "close-up photo of the "
                      + "affected plant part only.");
                }
            }

            // ── Check 3: Label keyword sanity check ───
            // Predicted label must contain a known
            // crop or disease keyword
            bool hasValidKeyword = ValidCropKeywords
                .Any(k => label.Contains(k));

            if (!hasValidKeyword)
            {
                _logger.LogWarning(
                    "Label rejected — '{Label}' has "
                  + "no valid crop keyword", label);

                return PredictionResponse.Failure(
                    "The prediction did not match any "
                  + "known crop or disease pattern. "
                  + "Please upload a photo of a "
                  + "crop plant or leaf.");
            }

            // ── All checks passed ─────────────────────
            _logger.LogInformation(
                "Prediction accepted → "
              + "Label: {Label} | Conf: {Conf:P1}",
                label, conf);

            return response;
        }

        // ═════════════════════════════════════════════
        // PRIVATE: ONNX Pipeline
        // ═════════════════════════════════════════════

        private async Task<PredictionResponse>
            RunOnnxPipelineAsync(string imagePath)
        {
            var tensor = await _preprocessing
                .PreprocessAsync(imagePath);

            var response = await _inference
                .RunInferenceAsync(tensor);

            return response;
        }

        // ═════════════════════════════════════════════
        // PRIVATE: Python API Pipeline (fallback)
        // ═════════════════════════════════════════════

        private async Task<PredictionResponse>
            RunPythonApiPipelineAsync(
                IFormFile imageFile,
                string savedPath)
        {
            try
            {
                using var client = _httpClientFactory
                    .CreateClient("PythonAPI");

                await using var stream =
                    imageFile.OpenReadStream();
                using var content =
                    new MultipartFormDataContent();
                using var fileContent =
                    new StreamContent(stream);

                fileContent.Headers.ContentType =
                    new System.Net.Http.Headers
                        .MediaTypeHeaderValue(
                            imageFile.ContentType);

                content.Add(
                    fileContent, "file",
                    imageFile.FileName);

                var httpResponse = await client
                    .PostAsync("/predict", content);

                if (!httpResponse.IsSuccessStatusCode)
                    return await RunOnnxPipelineAsync(
                        savedPath);

                var result = await httpResponse.Content
                    .ReadFromJsonAsync<PythonApiResponse>();

                if (result is null || !result.Success)
                    return await RunOnnxPipelineAsync(
                        savedPath);

                return new PredictionResponse
                {
                    IsSuccess = true,
                    PredictedLabel = result.Label,
                    Confidence = result.Confidence,
                    ImagePath = savedPath,
                    AllScores = result
                        .TopPredictions
                        .ToDictionary(
                            p => p.Label,
                            p => (double)p.Confidence)
                };
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Python API unavailable — "
                  + "falling back to ONNX direct");

                return await RunOnnxPipelineAsync(
                    savedPath);
            }
        }

        // ═════════════════════════════════════════════
        // PRIVATE: Image Saving
        // ═════════════════════════════════════════════

        private async Task<string> SaveImageAsync(
            IFormFile file)
        {
            var folder = System.IO.Path.Combine(
                _environment.WebRootPath,
                "uploads", "crops");

            System.IO.Directory.CreateDirectory(folder);

            var ext = System.IO.Path
                .GetExtension(file.FileName)
                .ToLowerInvariant();

            var fileName =
                $"{Guid.NewGuid():N}{ext}";

            var fullPath = System.IO.Path.Combine(
                folder, fileName);

            await using var stream =
                new System.IO.FileStream(
                    fullPath,
                    System.IO.FileMode.Create);

            await file.CopyToAsync(stream);

            return $"/uploads/crops/{fileName}";
        }
    }

    // ═══════════════════════════════════════════════
    // INTERNAL DTOs for Python API response
    // ═══════════════════════════════════════════════

    internal class PythonApiResponse
    {
        public bool Success { get; set; }
        public string Label { get; set; }
            = string.Empty;
        public float Confidence { get; set; }
        public string Error { get; set; }
            = string.Empty;
        public List<PythonPredItem> TopPredictions
        { get; set; } = new();
    }

    internal class PythonPredItem
    {
        public string Label { get; set; }
            = string.Empty;
        public float Confidence { get; set; }
    }
}