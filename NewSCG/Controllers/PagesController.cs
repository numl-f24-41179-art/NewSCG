using Microsoft.AspNetCore.Mvc;

namespace NewSCG.Controllers
{
    public class PagesController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
