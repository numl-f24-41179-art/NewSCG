using Microsoft.AspNetCore.Mvc;

namespace NewSCG.Controllers
{
    public class AboutController : Controller
    {
        [HttpGet]
        public IActionResult Index() => View();
    }
}