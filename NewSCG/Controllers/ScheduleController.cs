using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewSCG.Data;
using NewSCG.Models;

namespace NewSCG.Controllers
{
    [Authorize]
    public class ScheduleController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser>
            _userManager;

        public ScheduleController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            // Auto-generate a smart schedule based
            // on the user's last detected diseases
            var recentDiseases = await _context
                .UserReports
                .Include(r => r.DetectedDisease)
                .Where(r => r.UserId == userId
                    && r.CreatedAt >= DateTime.UtcNow
                        .AddMonths(-1))
                .OrderByDescending(r => r.CreatedAt)
                .Take(10)
                .ToListAsync();

            var schedule = GenerateSmartSchedule(
                recentDiseases);

            return View(schedule);
        }

        private List<ScheduleItem> GenerateSmartSchedule(
            List<UserReport> reports)
        {
            var items = new List<ScheduleItem>();
            var now = DateTime.Now;

            // Always: weekly inspection
            items.Add(new ScheduleItem
            {
                Title = "Weekly Crop Inspection",
                Description = "Visually inspect all crops "
                            + "for early disease signs. "
                            + "Upload any suspicious "
                            + "images to NewSCG for "
                            + "AI analysis.",
                DueDate = now.AddDays(7),
                Priority = "Medium",
                Icon = "fa-search",
                Color = "#0288d1",
                Category = "Monitoring"
            });

            // If any critical disease was found
            bool hasCritical = reports.Any(r =>
                r.DetectedDisease?.Severity
                    == "Critical");

            if (hasCritical)
            {
                items.Add(new ScheduleItem
                {
                    Title = "Emergency Field Check",
                    Description = "Critical disease detected "
                                + "recently. Inspect and "
                                + "apply second treatment "
                                + "round immediately.",
                    DueDate = now.AddDays(2),
                    Priority = "Critical",
                    Icon = "fa-exclamation-triangle",
                    Color = "#e53935",
                    Category = "Treatment"
                });
            }

            // Seasonal preventive spray
            items.Add(new ScheduleItem
            {
                Title = "Preventive Fungicide Spray",
                Description = "Apply preventive treatment "
                            + "to healthy crops as "
                            + "protection against "
                            + "upcoming wet season.",
                DueDate = now.AddDays(14),
                Priority = "High",
                Icon = "fa-spray-can",
                Color = "#2d8a4e",
                Category = "Treatment"
            });

            // Soil health
            items.Add(new ScheduleItem
            {
                Title = "Soil Nutrition Check",
                Description = "Test soil NPK levels and "
                            + "adjust fertilization to "
                            + "boost crop immunity "
                            + "against disease.",
                DueDate = now.AddDays(21),
                Priority = "Medium",
                Icon = "fa-mountain",
                Color = "#7b1fa2",
                Category = "Maintenance"
            });

            // AI re-analysis reminder
            items.Add(new ScheduleItem
            {
                Title = "AI Progress Analysis",
                Description = "Upload photos of previously "
                            + "affected plants to track "
                            + "treatment effectiveness "
                            + "using AI comparison.",
                DueDate = now.AddDays(10),
                Priority = "High",
                Icon = "fa-robot",
                Color = "#e65100",
                Category = "Monitoring"
            });

            return items
                .OrderBy(i => i.DueDate)
                .ToList();
        }
    }

    public class ScheduleItem
    {
        public string Title { get; set; } = "";
        public string Description { get; set; } = "";
        public DateTime DueDate { get; set; }
        public string Priority { get; set; } = "";
        public string Icon { get; set; } = "";
        public string Color { get; set; } = "";
        public string Category { get; set; } = "";
        public bool Completed { get; set; }

        public int DaysUntilDue =>
            (DueDate.Date - DateTime.Today).Days;

        public string DueDateDisplay =>
            DaysUntilDue == 0 ? "Today" :
            DaysUntilDue == 1 ? "Tomorrow" :
            DaysUntilDue < 0 ?
                $"{Math.Abs(DaysUntilDue)} days overdue" :
            $"In {DaysUntilDue} days";

        public string UrgencyColor =>
            DaysUntilDue < 0 ? "#e53935" :
            DaysUntilDue <= 2 ? "#f9a825" :
            "#2d8a4e";
    }
}