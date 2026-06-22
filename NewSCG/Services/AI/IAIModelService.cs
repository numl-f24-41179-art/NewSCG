using Microsoft.ML.OnnxRuntime;

namespace NewSCG.Services.AI
{
    /// <summary>
    /// Contract for loading and exposing the ONNX inference session.
    /// Implemented as Singleton — model is loaded once at startup.
    /// </summary>
    public interface IAIModelService
    {
        /// <summary>The active ONNX inference session.</summary>
        InferenceSession InferenceSession { get; }

        /// <summary>Input node name expected by the ONNX model.</summary>
        string InputName { get; }

        /// <summary>Output node name expected by the ONNX model.</summary>
        string OutputName { get; }

        /// <summary>Whether the model loaded successfully.</summary>
        bool IsModelLoaded { get; }
    }
}