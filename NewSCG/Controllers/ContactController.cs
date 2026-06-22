using Microsoft.AspNetCore.Mvc;
using NewSCG.Models;

namespace NewSCG.Controllers
{
    public class ContactController : Controller
    {
        private readonly ILogger<ContactController> _logger;

        public ContactController(
            ILogger<ContactController> logger)
        {
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index() =>
            View(new ContactViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Index(ContactViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            _logger.LogInformation(
                "Contact form submitted by {Name} ({Email}): {Subject}",
                model.Name, model.Email, model.Subject);

            TempData["SuccessMessage"] =
                $"Thank you {model.Name}! " +
                "Your message has been received. " +
                "We will get back to you within 24 hours.";

            return RedirectToAction(nameof(Index));
        }
    }
}