using Microsoft.AspNetCore.Mvc;
using NewSCG.Repositories;
using NewSCG.Services;
using NewSCG.ViewModels;

namespace NewSCG.Controllers
{
    /// <summary>
    /// Displays the disease library — list and detail pages.
    /// Read-only for regular users. Admin management is in AdminController.
    /// </summary>
    public class DiseaseController : Controller
    {
        private readonly IDiseaseService _diseaseService;
        private readonly ILogger<DiseaseController> _logger;

        public DiseaseController(
            IDiseaseService diseaseService,
            ILogger<DiseaseController> logger)
        {
            _diseaseService = diseaseService
                ?? throw new ArgumentNullException(nameof(diseaseService));
            _logger = logger
                ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════════
        // INDEX — Disease Library
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Lists all active diseases with optional search and severity filter.
        /// Public — no login required to browse the disease library.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            string? severity)
        {
            var diseases = string.IsNullOrWhiteSpace(searchTerm)
                ? await _diseaseService.GetActiveDiseasesAsync()
                : await _diseaseService.SearchDiseasesAsync(searchTerm);

            // Apply severity filter if provided
            if (!string.IsNullOrWhiteSpace(severity))
            {
                diseases = diseases
                    .Where(d => d.Severity != null &&
                                d.Severity.Equals(
                                    severity,
                                    StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var model = new DiseaseListViewModel
            {
                Diseases = diseases.ToList(),
                SearchTerm = searchTerm ?? string.Empty,
                SelectedSeverity = severity ?? string.Empty,
                TotalCount = diseases.Count()
            };

            return View(model);
        }

        // ════════════════════════════════════════════════════════════════════
        // DETAILS — Full Disease Info
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Shows full details for a single disease including
        /// all symptoms, treatments, and affected crops.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
                return BadRequest();

            var disease = await _diseaseService.GetDiseaseWithDetailsAsync(id);

            if (disease is null)
            {
                _logger.LogWarning(
                    "Disease details requested for non-existent ID: {Id}", id);
                return NotFound();
            }

            var model = new DiseaseDetailsViewModel
            {
                Disease = disease,
                Symptoms = disease.DiseaseSymptoms
                    .Select(ds => ds.Symptom)
                    .OrderBy(s => s.Name)
                    .ToList(),
                Treatments = disease.DiseaseTreatments
                    .Select(dt => dt.Treatment)
                    .OrderBy(t => t.Type)
                    .ToList(),
                AffectedCrops = disease.CropDiseases
                    .Select(cd => cd.Crop)
                    .OrderBy(c => c.Name)
                    .ToList()
            };

            return View(model);
        }
    }
}