using Microsoft.Extensions.Options;
using Microsoft.ML.OnnxRuntime.Tensors;
using NewSCG.AI.Config;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

namespace NewSCG.Services.AI
{
    /// <summary>
    /// Loads a crop image from disk and converts it into a
    /// normalized NCHW float32 tensor for ONNX inference.
    /// Normalization uses the same ImageNet mean/std used during training.
    /// </summary>
    public class ImagePreprocessingService : IImagePreprocessingService
    {
        private readonly AISettings _aiSettings;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<ImagePreprocessingService> _logger;

        public ImagePreprocessingService(
            IOptions<AISettings> aiSettings,
            IWebHostEnvironment environment,
            ILogger<ImagePreprocessingService> logger)
        {
            _aiSettings = aiSettings.Value;
            _environment = environment;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<DenseTensor<float>> PreprocessAsync(
            string imagePath)
        {
            // Resolve full disk path
            var fullPath = imagePath.StartsWith('/')
                ? System.IO.Path.Combine(
                    _environment.WebRootPath,
                    imagePath.TrimStart('/'))
                : imagePath;

            if (!System.IO.File.Exists(fullPath))
                throw new FileNotFoundException(
                    $"Image not found: {fullPath}");

            var w = _aiSettings.InputWidth;
            var h = _aiSettings.InputHeight;

            _logger.LogDebug(
                "Preprocessing image: {Path} → [{W}x{H}]",
                fullPath, w, h);

            // Load and resize using ImageSharp
            using var image = await Image
                .LoadAsync<Rgb24>(fullPath);

            image.Mutate(x => x.Resize(new ResizeOptions
            {
                Size = new Size(w, h),
                Mode = ResizeMode.Stretch
            }));

            // Allocate NCHW tensor [1, 3, H, W]
            var tensor = new DenseTensor<float>(
                new[] { 1, 3, h, w });

            var mean = _aiSettings.Mean;
            var std = _aiSettings.Std;

            // Populate tensor — same normalization as training
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var pixel = image[x, y];

                    // (pixel / 255 - mean) / std
                    tensor[0, 0, y, x] =
                        (pixel.R / 255f - mean[0]) / std[0]; // R
                    tensor[0, 1, y, x] =
                        (pixel.G / 255f - mean[1]) / std[1]; // G
                    tensor[0, 2, y, x] =
                        (pixel.B / 255f - mean[2]) / std[2]; // B
                }
            }

            return tensor;
        }
    }
}