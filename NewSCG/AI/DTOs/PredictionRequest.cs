namespace NewSCG.AI.DTOs
{
    /// <summary>
    /// Data sent to the AI model (or Python API) for a prediction.
    /// </summary>
    public class PredictionRequest
    {
        /// <summary>Relative path to the saved image under wwwroot/.</summary>
        public string ImagePath { get; set; } = string.Empty;

        /// <summary>Raw image bytes — used when calling Python API bridge.</summary>
        public byte[]? ImageBytes { get; set; }
    }
}