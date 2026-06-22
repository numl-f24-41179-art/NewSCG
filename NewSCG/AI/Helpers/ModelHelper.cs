using System.Text.Json;

namespace NewSCG.AI.Helpers
{
    /// <summary>
    /// Static utility class for ONNX model operations in NewSCG.
    /// Handles label loading, Softmax, Top-N extraction,
    /// and confidence formatting — keeping InferenceService clean.
    /// </summary>
    public static class ModelHelper
    {
        // ────────────────────────────────────────────────────────────────────
        // LABEL MAP
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Loads the labels.json file and returns a dictionary
        /// mapping index → label string.
        /// Expected JSON format: { "0": "wheat_leaf_rust", "1": "rice_blast" }
        /// </summary>
        public static async Task<Dictionary<int, string>> LoadLabelsAsync(
            string labelsFilePath)
        {
            if (string.IsNullOrWhiteSpace(labelsFilePath))
                throw new ArgumentException(
                    "Labels file path cannot be empty.", nameof(labelsFilePath));

            if (!File.Exists(labelsFilePath))
                throw new FileNotFoundException(
                    $"labels.json not found at: {labelsFilePath}");

            var json = await File.ReadAllTextAsync(labelsFilePath);

            var raw = JsonSerializer.Deserialize<Dictionary<string, string>>(json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (raw == null || raw.Count == 0)
                throw new InvalidDataException(
                    "labels.json is empty or could not be parsed.");

            // Convert string keys to int keys: "0" → 0
            return raw.ToDictionary(
                kvp => int.Parse(kvp.Key),
                kvp => kvp.Value.Trim().ToLowerInvariant()
            );
        }

        /// <summary>
        /// Synchronous version of LoadLabelsAsync.
        /// Use only during application startup (e.g. in AIModelService).
        /// </summary>
        public static Dictionary<int, string> LoadLabels(string labelsFilePath)
        {
            return LoadLabelsAsync(labelsFilePath).GetAwaiter().GetResult();
        }

        // ────────────────────────────────────────────────────────────────────
        // SOFTMAX
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Converts raw ONNX output logits to a probability distribution
        /// that sums to 1.0 using the numerically stable Softmax formula.
        /// </summary>
        public static float[] Softmax(float[] logits)
        {
            if (logits == null || logits.Length == 0)
                throw new ArgumentException(
                    "Logits array cannot be null or empty.", nameof(logits));

            // Subtract max for numerical stability (prevents float overflow)
            var maxLogit = logits.Max();
            var exps = logits.Select(l => MathF.Exp(l - maxLogit)).ToArray();
            var sumExps = exps.Sum();

            return exps.Select(e => e / sumExps).ToArray();
        }

        /// <summary>
        /// Applies Softmax only if the scores don't already sum to ~1.0.
        /// Safe to call on both raw logits and already-normalized outputs.
        /// </summary>
        public static float[] EnsureSoftmax(float[] scores)
        {
            var sum = scores.Sum();

            // If already a valid probability distribution, return as-is
            const float tolerance = 0.01f;
            if (MathF.Abs(sum - 1.0f) < tolerance)
                return scores;

            return Softmax(scores);
        }

        // ────────────────────────────────────────────────────────────────────
        // TOP-N PREDICTIONS
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns the top N predictions sorted by confidence descending.
        /// Returns a list of (label, confidence) tuples.
        /// </summary>
        public static List<(string Label, float Confidence)> GetTopPredictions(
            float[] probabilities,
            Dictionary<int, string> labelMap,
            int topN = 3)
        {
            if (probabilities == null || probabilities.Length == 0)
                return new List<(string, float)>();

            topN = Math.Min(topN, probabilities.Length);

            return probabilities
                .Select((score, index) => (
                    Label: labelMap.TryGetValue(index, out var label)
                        ? label
                        : $"class_{index}",
                    Confidence: score
                ))
                .OrderByDescending(x => x.Confidence)
                .Take(topN)
                .ToList();
        }

        /// <summary>
        /// Returns the single top prediction (label + confidence).
        /// </summary>
        public static (string Label, float Confidence) GetTopPrediction(
            float[] probabilities,
            Dictionary<int, string> labelMap)
        {
            var top = GetTopPredictions(probabilities, labelMap, topN: 1);

            return top.Count > 0
                ? top[0]
                : ("unknown", 0f);
        }

        /// <summary>
        /// Returns all predictions as a dictionary of label → confidence.
        /// Used for the AlternativeScores display in DiseaseResultViewModel.
        /// </summary>
        public static Dictionary<string, double> GetAllScores(
            float[] probabilities,
            Dictionary<int, string> labelMap)
        {
            return probabilities
                .Select((score, index) => (
                    Label: labelMap.TryGetValue(index, out var label)
                        ? label
                        : $"class_{index}",
                    Score: (double)score
                ))
                .OrderByDescending(x => x.Score)
                .ToDictionary(x => x.Label, x => x.Score);
        }

        // ────────────────────────────────────────────────────────────────────
        // CONFIDENCE THRESHOLD
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns true if the confidence meets or exceeds the threshold.
        /// Threshold is read from AISettings:ConfidenceThreshold (default 0.70).
        /// </summary>
        public static bool MeetsConfidenceThreshold(
            float confidence,
            float threshold = 0.70f)
        {
            return confidence >= threshold;
        }

        /// <summary>
        /// Returns a human-readable confidence level description.
        /// Used for showing confidence context to the farmer in the result UI.
        /// </summary>
        public static string GetConfidenceDescription(float confidence)
        {
            return confidence switch
            {
                >= 0.90f => "Very High Confidence",
                >= 0.75f => "High Confidence",
                >= 0.55f => "Moderate Confidence",
                >= 0.40f => "Low Confidence",
                _ => "Inconclusive — please consult an agronomist"
            };
        }

        // ────────────────────────────────────────────────────────────────────
        // LABEL FORMATTING
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Converts a snake_case model label to a human-readable display name.
        /// e.g. "wheat_leaf_rust" → "Wheat Leaf Rust"
        /// </summary>
        public static string FormatLabelForDisplay(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
                return "Unknown";

            return System.Globalization.CultureInfo.CurrentCulture
                .TextInfo
                .ToTitleCase(label.Replace('_', ' ').Trim());
        }

        /// <summary>
        /// Returns true if the predicted label indicates a healthy crop.
        /// </summary>
        public static bool IsHealthyPrediction(string label)
        {
            return label.Equals("healthy", StringComparison.OrdinalIgnoreCase);
        }

        // ────────────────────────────────────────────────────────────────────
        // MODEL METADATA
        // ────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns a summary of model metadata for the Admin dashboard.
        /// Shows model file size, number of labels, and load status.
        /// </summary>
        public static ModelMetadata GetModelMetadata(
            string modelFilePath,
            Dictionary<int, string> labelMap)
        {
            var fileInfo = new FileInfo(modelFilePath);

            return new ModelMetadata
            {
                ModelFileName = fileInfo.Name,
                ModelFileSizeMb = fileInfo.Exists
                    ? Math.Round(fileInfo.Length / (1024.0 * 1024.0), 2)
                    : 0,
                TotalLabels = labelMap.Count,
                Labels = labelMap.Values.ToList(),
                LastModified = fileInfo.Exists ? fileInfo.LastWriteTimeUtc : null,
                ModelExists = fileInfo.Exists
            };
        }
    }

    // ────────────────────────────────────────────────────────────────────────
    // SUPPORTING DTO
    // ────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Metadata about the loaded ONNX model.
    /// Displayed on the Admin Dashboard for system health monitoring.
    /// </summary>
    public class ModelMetadata
    {
        public string ModelFileName { get; set; } = string.Empty;
        public double ModelFileSizeMb { get; set; }
        public int TotalLabels { get; set; }
        public List<string> Labels { get; set; } = new();
        public DateTime? LastModified { get; set; }
        public bool ModelExists { get; set; }
    }
}