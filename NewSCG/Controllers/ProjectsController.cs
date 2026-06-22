using Microsoft.AspNetCore.Mvc;

namespace NewSCG.Controllers
{
    public class ProjectsController : Controller
    {
        [HttpGet]
        public IActionResult Index() => View();
    }
}