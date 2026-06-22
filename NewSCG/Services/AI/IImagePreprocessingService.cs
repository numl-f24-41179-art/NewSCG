using Microsoft.ML.OnnxRuntime.Tensors;

namespace NewSCG.Services.AI
{
    /// <summary>
    /// Contract for converting a raw image file into a
    /// normalized float tensor ready for ONNX inference.
    /// </summary>
    public interface IImagePreprocessingService
    {
        /// <summary>
        /// Loads the image from the given path, resizes it to the model's
        /// expected dimensions (224×224), normalizes pixel values,
        /// and returns a DenseTensor in NCHW format [1, 3, H, W].
        /// </summary>
        Task<DenseTensor<float>> PreprocessAsync(string imagePath);
    }
}