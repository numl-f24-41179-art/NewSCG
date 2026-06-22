using Microsoft.AspNetCore.Mvc;

namespace NewSCG.Controllers
{
    /// <summary>
    /// Handles all public-facing service pages.
    /// No authentication required.
    /// </summary>
    public class ServicesController : Controller
    {
        [HttpGet]
        public IActionResult Index() => View();

        [HttpGet]
        public IActionResult OrganicFarming() => View();

        [HttpGet]
        public IActionResult CropProduction() => View();

        [HttpGet]
        public IActionResult FarmManagement() => View();

        [HttpGet]
        public IActionResult SoilImprovement() => View();

        [HttpGet]
        public IActionResult IrrigationSystems() => View();
    }
}