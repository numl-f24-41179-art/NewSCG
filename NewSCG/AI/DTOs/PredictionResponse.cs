namespace NewSCG.AI.DTOs
{
    /// <summary>
    /// Structured result returned by the full AI inference pipeline.
    /// </summary>
    public class PredictionResponse
    {
        public bool IsSuccess { get; set; }

        /// <summary>The top predicted label — matches Disease.ModelLabel in DB.</summary>
        public string PredictedLabel { get; set; } = string.Empty;

        /// <summary>Confidence score for the top prediction (0.0 – 1.0).</summary>
        public float Confidence { get; set; }

        /// <summary>Confidence as percentage string, e.g. "87.4%"</summary>
        public string ConfidencePercent =>
            $"{Confidence * 100:F1}%";

        /// <summary>Relative path to the saved image.</summary>
        public string ImagePath { get; set; } = string.Empty;

        /// <summary>Error message if IsSuccess is false.</summary>
        public string? ErrorMessage { get; set; }

        /// <summary>All label scores — useful for showing top-N results in UI.</summary>
        public Dictionary<string, double> AllScores { get; set; } = new();

        /// <summary>Factory method for failed predictions.</summary>
        public static PredictionResponse Failure(string errorMessage) => new()
        {
            IsSuccess = false,
            ErrorMessage = errorMessage
        };
    }
}