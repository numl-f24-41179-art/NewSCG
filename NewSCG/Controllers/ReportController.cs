using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewSCG.Data;
using NewSCG.Models;
using NewSCG.Repositories;
using NewSCG.ViewModels;
using System.IO;                  // ← Add this

namespace NewSCG.Controllers
{
    /// <summary>
    /// Manages the user's AI prediction report history.
    /// All actions require authentication — users can only
    /// see and manage their own reports.
    /// </summary>
    [Authorize]
    public class ReportController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IDiseaseRepository _diseaseRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<ReportController> _logger;

        public ReportController(
            ApplicationDbContext context,
            IDiseaseRepository diseaseRepository,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment,
            ILogger<ReportController> logger)
        {
            _context = context
                ?? throw new ArgumentNullException(nameof(context));
            _diseaseRepository = diseaseRepository
                ?? throw new ArgumentNullException(nameof(diseaseRepository));
            _userManager = userManager
                ?? throw new ArgumentNullException(nameof(userManager));
            _environment = environment
                ?? throw new ArgumentNullException(nameof(environment));
            _logger = logger
                ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════════
        // HISTORY — List all reports for current user
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Displays paginated prediction history for the logged-in user.
        /// Supports filtering by status and date range.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> History(
            string? status,
            string? search,
            int page = 1)
        {
            const int pageSize = 10;
            var userId = _userManager.GetUserId(User)!;

            // ── Base query — current user's reports only ──────────────────────
            var query = _context.UserReports
                .Include(r => r.DetectedDisease)
                .Where(r => r.UserId == userId)
                .AsQueryable();

            // ── Apply status filter ───────────────────────────────────────────
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(r =>
                    r.Status.ToLower() == status.ToLower());
            }

            // ── Apply search filter (searches predicted label) ────────────────
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(r =>
                    r.PredictedLabel.Contains(search) ||
                    (r.DetectedDisease != null &&
                     r.DetectedDisease.Name.Contains(search)));
            }

            // ── Total count for pagination ────────────────────────────────────
            var totalCount = await query.CountAsync();

            // ── Fetch paginated results ───────────────────────────────────────
            var reports = await query
                .OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // ── Summary stats for dashboard cards ────────────────────────────
            var allUserReports = _context.UserReports
                .Where(r => r.UserId == userId);

            var totalReports = await allUserReports.CountAsync();
            var healthyCount = await allUserReports
                .CountAsync(r => r.PredictedLabel.ToLower() == "healthy");
            var diseaseCount = await allUserReports
                .CountAsync(r => r.PredictedLabel.ToLower() != "healthy");
            var avgConfidence = totalReports > 0
                ? await allUserReports.AverageAsync(r => r.ConfidenceScore)
                : 0;

            var model = new ReportHistoryViewModel
            {
                Reports = reports,
                CurrentPage = page,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
                TotalCount = totalCount,
                StatusFilter = status ?? string.Empty,
                SearchTerm = search ?? string.Empty,
                TotalReports = totalReports,
                HealthyCount = healthyCount,
                DiseaseCount = diseaseCount,
                AvgConfidence = Math.Round(avgConfidence, 1)
            };

            return View(model);
        }

        // ════════════════════════════════════════════════════════════════════
        // DETAILS — Single report full view
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Shows full details of a single report including
        /// disease info, symptoms, and treatments.
        /// Ensures the report belongs to the current user.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User)!;

            var report = await _context.UserReports
                .Include(r => r.DetectedDisease)
                .Include(r => r.User)
                .Where(r => r.Id == id && r.UserId == userId)
                .FirstOrDefaultAsync();

            if (report is null)
            {
                _logger.LogWarning(
                    "Report {ReportId} not found for user {UserId}.",
                    id, userId);
                return NotFound();
            }

            // Load full disease details with symptoms and treatments
            Disease? diseaseWithDetails = null;
            if (report.DetectedDiseaseId.HasValue)
            {
                diseaseWithDetails = await _diseaseRepository
                    .GetByIdWithDetailsAsync(report.DetectedDiseaseId.Value);
            }

            var model = new ReportDetailsViewModel
            {
                Report = report,
                DetectedDisease = diseaseWithDetails,
                Symptoms = diseaseWithDetails?.DiseaseSymptoms
                    .Select(ds => ds.Symptom)
                    .OrderBy(s => s.Name)
                    .ToList() ?? new List<Symptom>(),
                Treatments = diseaseWithDetails?.DiseaseTreatments
                    .Select(dt => dt.Treatment)
                    .OrderBy(t => t.Type)
                    .ToList() ?? new List<Treatment>(),
                IsHealthy = report.PredictedLabel
                    .Equals("healthy", StringComparison.OrdinalIgnoreCase),
                ConfidencePercent = $"{report.ConfidenceScore:F1}%"
            };

            return View(model);
        }

        // ════════════════════════════════════════════════════════════════════
        // DELETE — Remove a single report
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Deletes a single report and its associated uploaded image.
        /// Only the owner can delete their own reports.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = _userManager.GetUserId(User)!;

            var report = await _context.UserReports
                .Where(r => r.Id == id && r.UserId == userId)
                .FirstOrDefaultAsync();

            if (report is null)
            {
                _logger.LogWarning(
                    "Delete attempt on report {ReportId} by user {UserId} — not found.",
                    id, userId);
                return NotFound();
            }

            // ── Delete the associated image file from disk ────────────────────
            DeleteReportImage(report.ImagePath);

            _context.UserReports.Remove(report);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Report {ReportId} deleted by user {UserId}.",
                id, userId);

            TempData["SuccessMessage"] = "Report deleted successfully.";
            return RedirectToAction(nameof(History));
        }

        // ════════════════════════════════════════════════════════════════════
        // DELETE ALL — Clear entire history
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Deletes ALL reports for the current user along with their images.
        /// Requires confirmation via POST to prevent accidental deletion.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAll()
        {
            var userId = _userManager.GetUserId(User)!;

            var allReports = await _context.UserReports
                .Where(r => r.UserId == userId)
                .ToListAsync();

            if (!allReports.Any())
            {
                TempData["InfoMessage"] = "You have no reports to delete.";
                return RedirectToAction(nameof(History));
            }

            // ── Delete all associated image files ─────────────────────────────
            foreach (var report in allReports)
                DeleteReportImage(report.ImagePath);

            _context.UserReports.RemoveRange(allReports);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "All {Count} reports deleted by user {UserId}.",
                allReports.Count, userId);

            TempData["SuccessMessage"] =
                $"All {allReports.Count} report(s) have been deleted.";

            return RedirectToAction(nameof(History));
        }

        // ════════════════════════════════════════════════════════════════════
        // ADD NOTES — Update notes on a report
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Allows the user to add or update personal notes on a report.
        /// Useful for tracking what actions were taken after diagnosis.
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateNotes(int id, string? notes)
        {
            var userId = _userManager.GetUserId(User)!;

            var report = await _context.UserReports
                .Where(r => r.Id == id && r.UserId == userId)
                .FirstOrDefaultAsync();

            if (report is null)
                return NotFound();

            report.Notes = notes?.Trim();
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Notes updated for report {ReportId} by user {UserId}.",
                id, userId);

            TempData["SuccessMessage"] = "Notes saved successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // ════════════════════════════════════════════════════════════════════
        // EXPORT — Download report as text summary
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Generates a plain-text summary of a report for download.
        /// Useful for farmers to share with agronomists.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Export(int id)
        {
            var userId = _userManager.GetUserId(User)!;

            var report = await _context.UserReports
                .Include(r => r.DetectedDisease)
                .Where(r => r.Id == id && r.UserId == userId)
                .FirstOrDefaultAsync();

            if (report is null)
                return NotFound();

            Disease? disease = null;
            if (report.DetectedDiseaseId.HasValue)
            {
                disease = await _diseaseRepository
                    .GetByIdWithDetailsAsync(report.DetectedDiseaseId.Value);
            }

            // ── Build plain-text report content ───────────────────────────────
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("═══════════════════════════════════════════");
            sb.AppendLine("        NewSCG — Crop Analysis Report      ");
            sb.AppendLine("═══════════════════════════════════════════");
            sb.AppendLine($"Report ID      : #{report.Id}");
            sb.AppendLine($"Date           : {report.CreatedAt:dd MMM yyyy HH:mm} UTC");
            sb.AppendLine($"Status         : {report.Status}");
            sb.AppendLine();
            sb.AppendLine("── AI PREDICTION ───────────────────────────");
            sb.AppendLine($"Predicted Label: {report.PredictedLabel}");
            sb.AppendLine($"Confidence     : {report.ConfidenceScore:F1}%");
            sb.AppendLine();

            if (disease is not null)
            {
                sb.AppendLine("── DISEASE INFO ────────────────────────────");
                sb.AppendLine($"Disease Name   : {disease.Name}");
                sb.AppendLine($"Scientific Name: {disease.ScientificName ?? "N/A"}");
                sb.AppendLine($"Severity       : {disease.Severity ?? "Unknown"}");
                sb.AppendLine($"Description    : {disease.Description ?? "N/A"}");
                sb.AppendLine();

                var symptoms = disease.DiseaseSymptoms
                    .Select(ds => ds.Symptom).ToList();

                if (symptoms.Any())
                {
                    sb.AppendLine("── SYMPTOMS ────────────────────────────────");
                    foreach (var s in symptoms)
                        sb.AppendLine($"  • {s.Name} ({s.AffectedPart ?? "N/A"})");
                    sb.AppendLine();
                }

                var treatments = disease.DiseaseTreatments
                    .Select(dt => dt.Treatment).ToList();

                if (treatments.Any())
                {
                    sb.AppendLine("── TREATMENTS ──────────────────────────────");
                    foreach (var t in treatments)
                    {
                        sb.AppendLine($"  • {t.Name} [{t.Type ?? "N/A"}]");
                        if (!string.IsNullOrWhiteSpace(t.Dosage))
                            sb.AppendLine($"    Dosage: {t.Dosage}");
                    }
                    sb.AppendLine();
                }
            }

            if (!string.IsNullOrWhiteSpace(report.RecommendationSummary))
            {
                sb.AppendLine("── RECOMMENDATION ──────────────────────────");
                sb.AppendLine(report.RecommendationSummary);
                sb.AppendLine();
            }

            if (!string.IsNullOrWhiteSpace(report.Notes))
            {
                sb.AppendLine("── USER NOTES ──────────────────────────────");
                sb.AppendLine(report.Notes);
                sb.AppendLine();
            }

            sb.AppendLine("═══════════════════════════════════════════");
            sb.AppendLine("Generated by NewSCG — Smart Crop Guardian");
            sb.AppendLine("═══════════════════════════════════════════");

            var fileName = $"NewSCG_Report_{report.Id}_{DateTime.UtcNow:yyyyMMdd}.txt";
            var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());

            return File(bytes, "text/plain", fileName);
        }


        // Install NuGet: Install-Package DinkToPdf

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> ExportPdf(int id)
        {
            var userId = _userManager.GetUserId(User);
            var report = await _context.UserReports
                .Include(r => r.DetectedDisease)
                .ThenInclude(d => d!.DiseaseSymptoms)
                .ThenInclude(ds => ds.Symptom)
                .Include(r => r.DetectedDisease)
                .ThenInclude(d => d!.DiseaseTreatments)
                .ThenInclude(dt => dt.Treatment)
                .FirstOrDefaultAsync(r =>
                    r.Id == id && r.UserId == userId);

            if (report is null)
                return NotFound();

            var html = $@"
    <!DOCTYPE html>
    <html>
    <head>
    <meta charset='utf-8'/>
    <style>
        body {{
            font-family: 'Segoe UI', Arial, sans-serif;
            color: #1a2e1f;
            padding: 40px;
            font-size: 13px;
            line-height: 1.7;
        }}
        .header {{
            background: linear-gradient(
                135deg, #0d2818, #1a4731);
            color: white;
            padding: 30px;
            border-radius: 10px;
            margin-bottom: 25px;
        }}
        .header h1 {{
            margin: 0 0 5px;
            font-size: 22px;
        }}
        .section {{
            background: #f8fdf9;
            border-left: 4px solid #4caf50;
            border-radius: 8px;
            padding: 16px 20px;
            margin-bottom: 15px;
        }}
        .section h3 {{
            color: #0d2818;
            margin: 0 0 10px;
            font-size: 14px;
            text-transform: uppercase;
            letter-spacing: 0.05em;
        }}
        .badge {{
            display: inline-block;
            padding: 3px 10px;
            border-radius: 99px;
            font-size: 11px;
            font-weight: bold;
            background: #e8f5e9;
            color: #1b5e20;
        }}
        .badge-danger {{
            background: #fce4ec;
            color: #b71c1c;
        }}
        .footer {{
            text-align: center;
            color: #5a7a62;
            font-size: 11px;
            margin-top: 30px;
            padding-top: 15px;
            border-top: 1px solid #e0e0e0;
        }}
        table {{
            width: 100%;
            border-collapse: collapse;
        }}
        td {{
            padding: 6px 10px;
            border-bottom: 1px solid #e8f5e9;
        }}
        td:first-child {{
            font-weight: 600;
            color: #2d8a4e;
            width: 150px;
        }}
    </style>
    </head>
    <body>
    <div class='header'>
        <h1>🌿 NewSCG — Crop Analysis Report</h1>
        <p style='opacity:0.75;margin:0'>
            Smart Crop Guardian | AI-Powered Disease Detection
        </p>
    </div>

    <div class='section'>
        <h3>Report Information</h3>
        <table>
            <tr>
                <td>Report ID</td>
                <td>#{report.Id}</td>
            </tr>
            <tr>
                <td>Date</td>
                <td>
                    {report.CreatedAt:dd MMMM yyyy HH:mm}
                </td>
            </tr>
            <tr>
                <td>AI Label</td>
                <td>
                    <code>
                        {report.PredictedLabel}
                    </code>
                </td>
            </tr>
            <tr>
                <td>Confidence</td>
                <td>
                    <strong>
                        {report.ConfidenceScore:F1}%
                    </strong>
                </td>
            </tr>
            <tr>
                <td>Status</td>
                <td>{report.Status}</td>
            </tr>
        </table>
    </div>

    <div class='section'>
        <h3>Disease Information</h3>
        <table>
            <tr>
                <td>Disease Name</td>
                <td>
                    <strong>
                        {report.DetectedDisease?.Name
                                    ?? report.PredictedLabel}
                    </strong>
                </td>
            </tr>
            <tr>
                <td>Severity</td>
                <td>
                    <span class='badge
                        {(report.DetectedDisease?.Severity
                                  == "Critical" ? " badge-danger" : "")}'>
                        {report.DetectedDisease?.Severity
                                    ?? "Unknown"}
                    </span>
                </td>
            </tr>
            <tr>
                <td>Description</td>
                <td>
                    {report.DetectedDisease?.Description
                                ?? "N/A"}
                </td>
            </tr>
        </table>
    </div>

    {(report.Notes is not null ? $@"
    <div class='section'>
        <h3>Your Notes</h3>
        <p>{report.Notes}</p>
    </div>" : "")}

    <div class='footer'>
        <p>
            Generated by <strong>NewSCG</strong>
            — Smart Crop Guardian &nbsp;|&nbsp;
            {DateTime.Now:dd MMM yyyy HH:mm}
            &nbsp;|&nbsp; Powered by AI
        </p>
    </div>
    </body>
    </html>";

            // Return as HTML for now (browser can print to PDF)
            // For true PDF use DinkToPdf NuGet package
            return Content(html, "text/html");
        }

        // ════════════════════════════════════════════════════════════════════
        // PRIVATE HELPERS
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Deletes the uploaded image associated with a report from disk.
        /// Silently ignores missing files.
        /// </summary>
        private void DeleteReportImage(string? relativeImagePath)
        {
            if (string.IsNullOrWhiteSpace(relativeImagePath))
                return;

            try
            {
                var fullPath = System.IO.Path.Combine(
                    _environment.WebRootPath,
                    relativeImagePath.TrimStart('/'));

                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Failed to delete image at: {Path}", relativeImagePath);
            }
        }
    }
}