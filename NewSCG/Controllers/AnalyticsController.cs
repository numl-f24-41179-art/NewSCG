using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewSCG.Data;
using NewSCG.Models;
using NewSCG.ViewModels;

namespace NewSCG.Controllers
{
    [Authorize]
    public class AnalyticsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser>
            _userManager;

        public AnalyticsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);

            var reports = await _context.UserReports
                .Include(r => r.DetectedDisease)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            // ── Monthly trend (last 6 months) ──────────
            var now = DateTime.UtcNow;

            var monthly = Enumerable.Range(0, 6)
                .Select(i => now.AddMonths(-i))
                .Select(m => new MonthlyStatItem
                {
                    Month = m.ToString("MMM yyyy"),

                    Total = reports.Count(r =>
                        r.CreatedAt.Month == m.Month
                        && r.CreatedAt.Year == m.Year),

                    Healthy = reports.Count(r =>
                        r.CreatedAt.Month == m.Month
                        && r.CreatedAt.Year == m.Year
                        && r.PredictedLabel.Contains(
                            "healthy",
                            StringComparison
                                .OrdinalIgnoreCase)),
                })
                .Reverse()
                .ToList();

            // ── Disease frequency ───────────────────────
            // ✅ FIX 1: Cast ConfidenceScore to (double)
            // before Average() to avoid float ambiguity
            var topDiseases = reports
                .Where(r => !r.PredictedLabel
                    .Contains(
                        "healthy",
                        StringComparison.OrdinalIgnoreCase))
                .GroupBy(r =>
                    r.DetectedDisease?.Name
                    ?? r.PredictedLabel)
                .Select(g => new DiseaseFrequencyItem
                {
                    Name = g.Key
                        .Replace("_", " "),

                    Count = g.Count(),

                    // ✅ Cast to double before Average
                    AvgConf = Math.Round(
                        g.Average(r =>
                            (double)r.ConfidenceScore),
                        1)
                })
                .OrderByDescending(d => d.Count)
                .Take(6)
                .ToList();

            // ── Severity breakdown ──────────────────────
            var severityData = reports
                .Where(r => r.DetectedDisease != null)
                .GroupBy(r =>
                    r.DetectedDisease!.Severity
                    ?? "Unknown")
                .Select(g => new SeverityItem
                {
                    Severity = g.Key,
                    Count = g.Count()
                })
                .ToList();

            // ── Overall health score ────────────────────
            int total = reports.Count;

            int healthy = reports.Count(r =>
                r.PredictedLabel.Contains(
                    "healthy",
                    StringComparison.OrdinalIgnoreCase));

            double healthPct = total > 0
                ? Math.Round(
                    (double)healthy / total * 100, 1)
                : 0;

            string grade =
                healthPct >= 80 ? "A" :
                healthPct >= 65 ? "B" :
                healthPct >= 50 ? "C" : "D";

            // ── Avg confidence trend ────────────────────
            // ✅ FIX 2: Cast ConfidenceScore to (double)
            // before Average() to resolve float overload
            double avgConf = reports.Any()
                ? Math.Round(
                    reports.Average(r =>
                        (double)r.ConfidenceScore),
                    1)
                : 0;

            var vm = new FarmAnalyticsViewModel
            {
                TotalAnalyses = total,
                HealthyCount = healthy,
                DiseaseCount = total - healthy,
                HealthScore = healthPct,
                HealthGrade = grade,
                AvgConfidence = avgConf,
                MonthlyStats = monthly,
                TopDiseases = topDiseases,
                SeverityBreakdown = severityData,
                RecentReports = reports
                    .Take(5)
                    .ToList()
            };

            return View(vm);
        }
    }
}