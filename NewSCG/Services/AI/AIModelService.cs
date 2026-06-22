using Microsoft.ML.OnnxRuntime;

namespace NewSCG.Services.AI
{
    /// <summary>
    /// Singleton service that loads the ONNX model at startup
    /// and exposes the InferenceSession for use by InferenceService.
    /// </summary>
    public class AIModelService : IAIModelService, IDisposable
    {
        public InferenceSession InferenceSession { get; private set; } = null!;
        public string InputName { get; private set; } = string.Empty;
        public string OutputName { get; private set; } = string.Empty;
        public bool IsModelLoaded { get; private set; }

        private readonly ILogger<AIModelService> _logger;
        private bool _disposed;

        public AIModelService(
            IWebHostEnvironment environment,
            IConfiguration configuration,
            ILogger<AIModelService> logger)
        {
            _logger = logger
                ?? throw new ArgumentNullException(nameof(logger));

            LoadModel(environment, configuration);
        }

        private void LoadModel(
            IWebHostEnvironment environment,
            IConfiguration configuration)
        {
            try
            {
                var modelRelativePath = configuration["AISettings:ModelPath"]
                    ?? "AI/Models/crop_disease_model.onnx";

                var modelFullPath = Path.Combine(
                    environment.ContentRootPath, modelRelativePath);

                if (!File.Exists(modelFullPath))
                {
                    _logger.LogWarning(
                        "ONNX model not found at: {ModelPath}. " +
                        "AI features will be disabled until the model is placed correctly.",
                        modelFullPath);

                    IsModelLoaded = false;
                    return;
                }

                // ── Use default SessionOptions to avoid version-specific API issues ──
                InferenceSession = new InferenceSession(modelFullPath);

                // Read input/output node names directly from the loaded model
                InputName = InferenceSession.InputMetadata.Keys.First();
                OutputName = InferenceSession.OutputMetadata.Keys.First();

                IsModelLoaded = true;

                _logger.LogInformation(
                    "ONNX model loaded. Path: {ModelPath} | " +
                    "Input: {InputName} | Output: {OutputName}",
                    modelFullPath, InputName, OutputName);
            }
            catch (Exception ex)
            {
                IsModelLoaded = false;
                _logger.LogError(ex,
                    "Failed to load ONNX model. AI features are disabled.");
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            InferenceSession?.Dispose();
            _disposed = true;
            GC.SuppressFinalize(this);
        }
    }
}