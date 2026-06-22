using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using NewSCG.AI.Config;
using NewSCG.AI.DTOs;
using NewSCG.AI.Helpers;
using System.Text.Json;

namespace NewSCG.Services.AI
{
    /// <summary>
    /// Runs ONNX inference on a preprocessed image tensor
    /// and maps output logits to a PredictionResponse.
    /// </summary>
    public class InferenceService : IInferenceService
    {
        private readonly IAIModelService _modelService;
        private readonly AISettings _aiSettings;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<InferenceService> _logger;

        // Cached per-request label map
        private Dictionary<int, string>? _labelMap;

        public InferenceService(
            IAIModelService modelService,
            IOptions<AISettings> aiSettings,
            IWebHostEnvironment environment,
            ILogger<InferenceService> logger)
        {
            _modelService = modelService;
            _aiSettings = aiSettings.Value;
            _environment = environment;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<PredictionResponse> RunInferenceAsync(
            DenseTensor<float> inputTensor)
        {
            if (!_modelService.IsModelLoaded)
            {
                _logger.LogWarning(
                    "Inference skipped — ONNX model not loaded.");
                return PredictionResponse.Failure(
                    "AI model is not available. " +
                    "Please contact support.");
            }

            try
            {
                // ── Build ONNX input ──────────────────────────────
                var inputs = new List<NamedOnnxValue>
                {
                    NamedOnnxValue.CreateFromTensor(
                        _modelService.InputName, inputTensor)
                };

                // ── Run inference (CPU-bound, no async needed) ────
                using var results =
                    _modelService.InferenceSession.Run(inputs);

                var rawLogits = results
                    .First(r => r.Name == _modelService.OutputName)
                    .AsEnumerable<float>()
                    .ToArray();

                // ── Apply Softmax ─────────────────────────────────
                var probabilities = ModelHelper.Softmax(rawLogits);

                // ── Load labels ───────────────────────────────────
                var labels = await GetLabelMapAsync();

                // ── Get top prediction ────────────────────────────
                var (topLabel, topConf) =
                    ModelHelper.GetTopPrediction(
                        probabilities, labels);

                // ── Get all scores for display ────────────────────
                var allScores =
                    ModelHelper.GetAllScores(
                        probabilities, labels);

                _logger.LogInformation(
                    "Inference complete. Label: {Label} | " +
                    "Confidence: {Conf:P2} | " +
                    "Threshold met: {ThresholdMet}",
                    topLabel, topConf,
                    ModelHelper.MeetsConfidenceThreshold(
                        topConf,
                        _aiSettings.ConfidenceThreshold));

                return new PredictionResponse
                {
                    IsSuccess = true,
                    PredictedLabel = topLabel,
                    Confidence = topConf,
                    AllScores = allScores
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ONNX inference failed.");
                return PredictionResponse.Failure(
                    $"Inference error: {ex.Message}");
            }
        }

        // ── Label loader ─────────────────────────────────────────
        private async Task<Dictionary<int, string>> GetLabelMapAsync()
        {
            if (_labelMap is not null)
                return _labelMap;

            var labelsPath = System.IO.Path.Combine(
                _environment.ContentRootPath,
                _aiSettings.LabelsPath);

            if (!System.IO.File.Exists(labelsPath))
            {
                _logger.LogError(
                    "labels.json not found: {Path}", labelsPath);
                return new Dictionary<int, string>();
            }

            var json = await System.IO.File
                .ReadAllTextAsync(labelsPath);

            var raw = JsonSerializer
                .Deserialize<Dictionary<string, string>>(json)
                ?? new Dictionary<string, string>();

            _labelMap = raw.ToDictionary(
                kvp => int.Parse(kvp.Key),
                kvp => kvp.Value.Trim().ToLowerInvariant());

            return _labelMap;
        }
    }
}