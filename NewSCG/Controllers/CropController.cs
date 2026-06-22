using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NewSCG.AI.Helpers;
using NewSCG.Data;
using NewSCG.Models;
using NewSCG.Repositories;
using NewSCG.Services;
using NewSCG.ViewModels;

namespace NewSCG.Controllers
{
    /// <summary>
    /// Handles crop search and AI disease detection.
    /// UploadIssue is public — no login required to try the AI.
    /// Reports are only saved for logged-in users.
    /// </summary>
    public class CropController : Controller  // ← Removed [Authorize] from here
    {
        private readonly IImageRecognitionService _imageRecognitionService;
        private readonly ICropRepository _cropRepository;
        private readonly IDiseaseRepository _diseaseRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<CropController> _logger;

        public CropController(
            IImageRecognitionService imageRecognitionService,
            ICropRepository cropRepository,
            IDiseaseRepository diseaseRepository,
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            ILogger<CropController> logger)
        {
            _imageRecognitionService = imageRecognitionService
                ?? throw new ArgumentNullException(
                    nameof(imageRecognitionService));
            _cropRepository = cropRepository
                ?? throw new ArgumentNullException(
                    nameof(cropRepository));
            _diseaseRepository = diseaseRepository
                ?? throw new ArgumentNullException(
                    nameof(diseaseRepository));
            _userManager = userManager
                ?? throw new ArgumentNullException(
                    nameof(userManager));
            _context = context
                ?? throw new ArgumentNullException(nameof(context));
            _environment = environment
                ?? throw new ArgumentNullException(
                    nameof(environment));
            _logger = logger
                ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════
        // SEARCH — Public, no login required
        // ════════════════════════════════════════════════════════════════

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Search(string? term)
        {
            var model = new CropSearchViewModel
            {
                SearchTerm = term ?? string.Empty
            };

            if (!string.IsNullOrWhiteSpace(term))
            {
                var results = await _cropRepository.SearchAsync(term);
                model.Results = results.ToList();
                model.ResultCount = model.Results.Count;

                _logger.LogInformation(
                    "Crop search: '{Term}' returned {Count} results.",
                    term, model.ResultCount);
            }
            else
            {
                var allCrops = await _cropRepository.GetActiveAsync();
                model.Results = allCrops.ToList();
                model.ResultCount = model.Results.Count;
            }

            return View(model);
        }

        // ════════════════════════════════════════════════════════════════
        // UPLOAD ISSUE — GET
        // Public — guests can try the AI without registering
        // ════════════════════════════════════════════════════════════════

        [HttpGet]
        [AllowAnonymous]                    // ← Anyone can access
        public async Task<IActionResult> UploadIssue()
        {
            var model = new CropIssueViewModel();
            await PopulateCropDropdownAsync();
            return View(model);
        }

        // ════════════════════════════════════════════════════════════════
        // UPLOAD ISSUE — POST (CORE AI FEATURE)
        // Public — guests get result but report not saved to DB
        // ════════════════════════════════════════════════════════════════

        [HttpPost]
        [AllowAnonymous]                    // ← Anyone can submit
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadIssue(CropIssueViewModel model)
        {
            await PopulateCropDropdownAsync();

            if (!ModelState.IsValid)
                return View(model);

            // ── Validate the uploaded image ──────────────────────────────
            var (isValid, validationError) = model.ValidateImage();

            if (!isValid)
            {
                ModelState.AddModelError(
                    nameof(model.ImageFile), validationError);
                return View(model);
            }

            try
            {
                _logger.LogInformation(
                    "Starting crop disease analysis. " +
                    "User: {User}",
                    User.Identity?.Name ?? "Guest");

                // ── Step 1: Run AI pipeline ──────────────────────────────
                var prediction = await _imageRecognitionService
                    .AnalyzeCropImageAsync(model.ImageFile!);

                if (!prediction.IsSuccess)
                {
                    // Add the failure reason to ModelState
                    // so it shows on the upload form
                    ModelState.AddModelError(
                        string.Empty,
                        prediction.ErrorMessage
                        ?? "Image analysis failed. "
                         + "Please upload a clear crop image.");

                    // Add extra guidance
                    TempData["AnalysisError"] = prediction.ErrorMessage;

                    return View(model);
                }


                // ── Step 2: Look up disease in DB ────────────────────────
                var matchedDisease = await _diseaseRepository
                    .GetByModelLabelAsync(prediction.PredictedLabel);

                // ── Step 3: Save report ONLY if user is logged in ────────
                int? savedReportId = null;

                if (User.Identity?.IsAuthenticated == true)
                {
                    var userId = _userManager.GetUserId(User)!;

                    var report = new UserReport
                    {
                        UserId = userId,
                        ImagePath = prediction.ImagePath,
                        PredictedLabel = prediction.PredictedLabel,
                        ConfidenceScore = (decimal)prediction.Confidence * 100,
                        DetectedDiseaseId = matchedDisease?.Id,
                        Status = ReportStatus.Completed,
                        CreatedAt = DateTime.UtcNow,
                        RecommendationSummary = BuildRecommendationSummary(
                            matchedDisease, prediction.Confidence)
                    };

                    _context.UserReports.Add(report);
                    await _context.SaveChangesAsync();
                    savedReportId = report.Id;

                    _logger.LogInformation(
                        "Report saved. ID: {ReportId} | " +
                        "Label: {Label} | Confidence: {Confidence:P2}",
                        report.Id,
                        prediction.PredictedLabel,
                        prediction.Confidence);
                }
                else
                {
                    // Guest user — result shown but not persisted
                    _logger.LogInformation(
                        "Guest analysis complete. " +
                        "Label: {Label} | Confidence: {Confidence:P2}",
                        prediction.PredictedLabel,
                        prediction.Confidence);
                }

                // ── Step 4: Build result ViewModel ───────────────────────
                var resultModel = new DiseaseResultViewModel
                {
                    PredictedLabel = prediction.PredictedLabel,
                    ConfidencePercent = prediction.ConfidencePercent,
                    ConfidenceValue = prediction.Confidence,
                    ImagePath = prediction.ImagePath,
                    IsHighConfidence = prediction.Confidence >= 0.70f,
                    AlternativeScores = prediction.AllScores
                        .OrderByDescending(x => x.Value)
                        .Take(5)
                        .ToDictionary(x => x.Key, x => x.Value),
                    DetectedDisease = matchedDisease,
                    Symptoms = matchedDisease?.DiseaseSymptoms
                        .Select(ds => ds.Symptom)
                        ?? Enumerable.Empty<Symptom>(),
                    Treatments = matchedDisease?.DiseaseTreatments
                        .Select(dt => dt.Treatment)
                        ?? Enumerable.Empty<Treatment>(),
                    CropName = model.CropName,
                    Region = model.Region,
                    ReportId = savedReportId ?? 0
                };

                // ── Step 5: Store result in TempData for guest users ─────
                // Logged-in users go to the saved Result page
                // Guest users see the result directly via TempData
                if (savedReportId.HasValue)
                {
                    return RedirectToAction(
                        nameof(Result),
                        new { id = savedReportId.Value });
                }

                // For guests — show result view directly
                return View("Result", resultModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Unexpected error during crop disease analysis.");

                ModelState.AddModelError(string.Empty,
                    "An unexpected error occurred. Please try again.");

                return View(model);
            }
        }

        // ════════════════════════════════════════════════════════════════
        // RESULT — Requires login (saved reports only)
        // ════════════════════════════════════════════════════════════════

        [HttpGet]
        [Authorize]                         // ← Only logged-in users
        public async Task<IActionResult> Result(int id)
        {
            var userId = _userManager.GetUserId(User);

            var report = await _context.UserReports
                .Where(r => r.Id == id && r.UserId == userId)
                .FirstOrDefaultAsync();

            if (report is null)
            {
                _logger.LogWarning(
                    "Report {ReportId} not found for user {UserId}.",
                    id, userId);
                return NotFound();
            }

            Disease? disease = null;
            if (report.DetectedDiseaseId.HasValue)
            {
                disease = await _diseaseRepository
                    .GetByIdWithDetailsAsync(
                        report.DetectedDiseaseId.Value);
            }

            var model = new DiseaseResultViewModel
            {
                PredictedLabel = report.PredictedLabel,
                ConfidencePercent = $"{report.ConfidenceScore:F1}%",
                ConfidenceValue = (float)(report.ConfidenceScore / 100),
                ImagePath = report.ImagePath,
                IsHighConfidence = report.ConfidenceScore >= 70,
                DetectedDisease = disease,
                Symptoms = disease?.DiseaseSymptoms
                    .Select(ds => ds.Symptom)
                    ?? Enumerable.Empty<Symptom>(),
                Treatments = disease?.DiseaseTreatments
                    .Select(dt => dt.Treatment)
                    ?? Enumerable.Empty<Treatment>(),
                ReportId = report.Id
            };

            return View(model);
        }

        // ════════════════════════════════════════════════════════════════
        // PRIVATE HELPERS
        // ════════════════════════════════════════════════════════════════

        private async Task PopulateCropDropdownAsync()
        {
            var crops = await _cropRepository.GetActiveAsync();
            ViewBag.CropList = new SelectList(crops, "Name", "Name");
        }

        private static string BuildRecommendationSummary(
            Disease? disease, float confidence)
        {
            if (disease is null)
                return "No matching disease found in the database. " +
                       "Please consult a local agronomist.";

            if (disease.ModelLabel.Equals(
                    "healthy", StringComparison.OrdinalIgnoreCase))
                return "Your crop appears healthy. " +
                       "Continue with regular monitoring.";

            return $"Detected: {disease.Name} " +
                   $"(Severity: {disease.Severity ?? "Unknown"}) " +
                   $"with {confidence * 100:F1}% confidence. " +
                   $"Please review the recommended treatments.";
        }
    }
}