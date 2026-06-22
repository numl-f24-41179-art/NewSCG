using Microsoft.ML.OnnxRuntime.Tensors;
using NewSCG.AI.DTOs;

namespace NewSCG.Services.AI
{
    /// <summary>
    /// Contract for running ONNX inference and returning a prediction result.
    /// </summary>
    public interface IInferenceService
    {
        /// <summary>
        /// Runs the preprocessed tensor through the ONNX model
        /// and returns a PredictionResponse with the top label and confidence.
        /// </summary>
        Task<PredictionResponse> RunInferenceAsync(DenseTensor<float> inputTensor);
    }
}