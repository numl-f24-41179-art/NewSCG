namespace NewSCG.Services
{
    /// <summary>
    /// Defines the contract for AI-powered crop image
    /// recognition and disease prediction.
    /// </summary>
    public interface IImageRecognitionService
    {
        /// <summary>
        /// Analyzes an uploaded crop image using the
        /// ONNX AI model and returns a prediction result.
        /// Includes confidence validation and rejection
        /// of non-plant images.
        /// </summary>
        /// <param name="imageFile">
        ///     The uploaded image file from the form.
        /// </param>
        /// <returns>
        ///     PredictionResponse with disease label,
        ///     confidence score, and all class scores.
        ///     Returns Failure if image is invalid or
        ///     confidence is below threshold.
        /// </returns>
        Task<NewSCG.AI.DTOs.PredictionResponse>
            AnalyzeCropImageAsync(
                Microsoft.AspNetCore.Http.IFormFile
                    imageFile);

        /// <summary>
        /// Analyzes a crop image from a file path that
        /// was already saved to disk.
        /// Used for re-analysis of existing reports.
        /// </summary>
        /// <param name="imagePath">
        ///     Relative web path to the image file.
        ///     e.g. /uploads/crops/abc123.jpg
        /// </param>
        /// <returns>
        ///     PredictionResponse with disease label
        ///     and confidence score.
        /// </returns>
        Task<NewSCG.AI.DTOs.PredictionResponse>
            AnalyzeCropImageFromPathAsync(
                string imagePath);
    }
}