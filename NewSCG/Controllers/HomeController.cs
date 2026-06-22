using Microsoft.AspNetCore.Mvc;
using NewSCG.Data;
using Microsoft.EntityFrameworkCore;

namespace NewSCG.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(
            ApplicationDbContext context,
            ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Pass live stats to the home page
            ViewBag.TotalDiseases =
                await _context.Diseases
                    .CountAsync(d => d.IsActive);
            ViewBag.TotalCrops =
                await _context.Crops
                    .CountAsync(c => c.IsActive);
            ViewBag.TotalReports =
                await _context.UserReports.CountAsync();

            return View();
        }

        [HttpGet]
        public IActionResult Error()
        {
            return View();
        }
    }
}