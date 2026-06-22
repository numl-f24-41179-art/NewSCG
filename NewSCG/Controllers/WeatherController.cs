using Microsoft.AspNetCore.Mvc;

namespace NewSCG.Controllers
{
    /// <summary>
    /// Provides weather-based farming recommendations
    /// using Open-Meteo free API (no API key needed).
    /// </summary>
    public class WeatherController : Controller
    {
        private readonly IHttpClientFactory _http;
        private readonly ILogger<WeatherController> _logger;

        public WeatherController(
            IHttpClientFactory http,
            ILogger<WeatherController> logger)
        {
            _http = http;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index() => View();

        /// <summary>
        /// Fetches live weather and returns farming
        /// recommendations as JSON for the UI.
        /// Uses Open-Meteo — completely free, no API key.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetWeather(
            double lat = 33.6844,
            double lon = 73.0479)
        {
            try
            {
                var client = _http.CreateClient();
                var url =
                    $"https://api.open-meteo.com/v1/forecast" +
                    $"?latitude={lat}&longitude={lon}" +
                    $"&current=temperature_2m," +
                    $"relative_humidity_2m," +
                    $"precipitation,wind_speed_10m," +
                    $"weather_code" +
                    $"&timezone=auto";

                var response = await client.GetAsync(url);
                var json = await response.Content
                    .ReadAsStringAsync();

                return Content(json, "application/json");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Weather fetch failed");
                return Json(new { error = ex.Message });
            }
        }
    }
}