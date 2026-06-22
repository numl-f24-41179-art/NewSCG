namespace NewSCG.AI.Config
{
    /// <summary>
    /// Strongly-typed AI configuration bound from appsettings.json.
    /// </summary>
    public class AISettings
    {
        // ONNX model file path (relative to ContentRoot)
        public string ModelPath { get; set; }
            = "AI/Models/crop_disease_model.onnx";

        // Labels JSON path
        public string LabelsPath { get; set; }
            = "AI/Models/labels.json";

        // Python API URL (optional — used if UseOnnxDirect = false)
        public string PythonApiUrl { get; set; }
            = "http://localhost:5001";

        // true  = ONNX Runtime in .NET (recommended)
        // false = Call Python FastAPI
        public bool UseOnnxDirect { get; set; } = true;

        // Input dimensions (must match training)
        public int InputWidth { get; set; } = 224;
        public int InputHeight { get; set; } = 224;

        // Minimum confidence to accept a prediction
        public float ConfidenceThreshold { get; set; } = 0.70f;

        // ImageNet normalization constants (must match training)
        public float[] Mean { get; set; }
            = { 0.485f, 0.456f, 0.406f };

        public float[] Std { get; set; }
            = { 0.229f, 0.224f, 0.225f };
    }
}