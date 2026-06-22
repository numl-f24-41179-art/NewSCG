using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NewSCG.Data;
using NewSCG.Models;
using NewSCG.ViewModels.Admin;

namespace NewSCG.Controllers
{
    /// <summary>
    /// Admin-only controller for managing all system data.
    /// Restricted to users with the "Admin" role.
    /// Covers: Dashboard, Users, Crops, Diseases, Symptoms, Treatments.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<AdminController> _logger;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment,
            ILogger<AdminController> logger)
        {
            _context = context
                ?? throw new ArgumentNullException(nameof(context));
            _userManager = userManager
                ?? throw new ArgumentNullException(nameof(userManager));
            _environment = environment
                ?? throw new ArgumentNullException(nameof(environment));
            _logger = logger
                ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════════
        // DASHBOARD
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var model = new AdminDashboardViewModel
            {
                // ── Counts ───────────────────────────────────────────────────
                TotalUsers = await _context.Users.CountAsync(),
                TotalCrops = await _context.Crops.CountAsync(),
                TotalDiseases = await _context.Diseases.CountAsync(),
                TotalSymptoms = await _context.Symptoms.CountAsync(),
                TotalTreatments = await _context.Treatments.CountAsync(),
                TotalReports = await _context.UserReports.CountAsync(),

                // ── Recent Reports ───────────────────────────────────────────
                RecentReports = await _context.UserReports
                    .Include(r => r.User)
                    .Include(r => r.DetectedDisease)
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(8)
                    .ToListAsync(),

                // ── Recent Users ─────────────────────────────────────────────
                RecentUsers = await _context.Users
                    .OrderByDescending(u => u.CreatedAt)
                    .Take(5)
                    .ToListAsync(),

                // ── Most Detected Diseases ───────────────────────────────────
                TopDiseases = await _context.UserReports
                    .Where(r => r.DetectedDiseaseId != null)
                    .GroupBy(r => r.DetectedDisease!.Name)
                    .Select(g => new DiseaseStatItem
                    {
                        DiseaseName = g.Key,
                        Count = g.Count()
                    })
                    .OrderByDescending(x => x.Count)
                    .Take(5)
                    .ToListAsync(),

                // ── Reports this month ───────────────────────────────────────
                ReportsThisMonth = await _context.UserReports
                    .CountAsync(r =>
                        r.CreatedAt.Month == DateTime.UtcNow.Month &&
                        r.CreatedAt.Year == DateTime.UtcNow.Year),

                // ── Avg Confidence ───────────────────────────────────────────
                AvgConfidence = await _context.UserReports.AnyAsync()
                    ? Math.Round(await _context.UserReports
                        .AverageAsync(r => (double)r.ConfidenceScore), 1)
                    : 0
            };

            return View(model);
        }

        // ════════════════════════════════════════════════════════════════════
        // MANAGE USERS
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> ManageUsers(string? search)
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(u =>
                    u.FullName.Contains(search) ||
                    u.Email!.Contains(search) ||
                    (u.FarmName != null && u.FarmName.Contains(search)));
            }

            var users = await query
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            // Get roles for each user
            var userRolesList = new List<AdminUserItem>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                userRolesList.Add(new AdminUserItem
                {
                    User = user,
                    Roles = roles.ToList()
                });
            }

            var model = new ManageUsersViewModel
            {
                Users = userRolesList,
                SearchTerm = search ?? string.Empty
            };

            return View(model);
        }

        /// <summary>
        /// Toggles a user's IsActive status (enable/disable account).
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserStatus(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user is null)
                return NotFound();

            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);

            _logger.LogInformation(
                "User {UserId} status toggled to {Status} by admin.",
                userId, user.IsActive ? "Active" : "Inactive");

            TempData["SuccessMessage"] =
                $"User {user.FullName} has been " +
                $"{(user.IsActive ? "activated" : "deactivated")}.";

            return RedirectToAction(nameof(ManageUsers));
        }

        // ════════════════════════════════════════════════════════════════════
        // MANAGE CROPS
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> ManageCrops(string? search)
        {
            var query = _context.Crops.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(c => c.Name.Contains(search));

            var crops = await query
                .OrderBy(c => c.Name)
                .ToListAsync();

            var model = new ManageCropsViewModel
            {
                Crops = crops,
                SearchTerm = search ?? string.Empty
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult CreateCrop() => View(new CropFormViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCrop(CropFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var crop = new Crop
            {
                Name = model.Name.Trim(),
                ScientificName = model.ScientificName?.Trim(),
                Description = model.Description?.Trim(),
                Season = model.Season?.Trim(),
                Region = model.Region?.Trim(),
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            // Handle image upload
            if (model.ImageFile != null && model.ImageFile.Length > 0)
                crop.ImagePath = await SaveImageAsync(
                    model.ImageFile, "uploads/crops");

            await _context.Crops.AddAsync(crop);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Crop created: {Name}", crop.Name);
            TempData["SuccessMessage"] = $"Crop '{crop.Name}' created successfully.";
            return RedirectToAction(nameof(ManageCrops));
        }

        [HttpGet]
        public async Task<IActionResult> EditCrop(int id)
        {
            var crop = await _context.Crops.FindAsync(id);
            if (crop is null) return NotFound();

            var model = new CropFormViewModel
            {
                Id = crop.Id,
                Name = crop.Name,
                ScientificName = crop.ScientificName,
                Description = crop.Description,
                Season = crop.Season,
                Region = crop.Region,
                IsActive = crop.IsActive,
                ExistingImagePath = crop.ImagePath
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCrop(CropFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var crop = await _context.Crops.FindAsync(model.Id);
            if (crop is null) return NotFound();

            crop.Name = model.Name.Trim();
            crop.ScientificName = model.ScientificName?.Trim();
            crop.Description = model.Description?.Trim();
            crop.Season = model.Season?.Trim();
            crop.Region = model.Region?.Trim();
            crop.IsActive = model.IsActive;
            crop.UpdatedAt = DateTime.UtcNow;

            // Handle new image upload
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                // Delete old image
                DeleteFileFromDisk(crop.ImagePath);
                crop.ImagePath = await SaveImageAsync(
                    model.ImageFile, "uploads/crops");
            }

            _context.Crops.Update(crop);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Crop updated: {Name}", crop.Name);
            TempData["SuccessMessage"] = $"Crop '{crop.Name}' updated successfully.";
            return RedirectToAction(nameof(ManageCrops));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCrop(int id)
        {
            var crop = await _context.Crops.FindAsync(id);
            if (crop is null) return NotFound();

            DeleteFileFromDisk(crop.ImagePath);
            _context.Crops.Remove(crop);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Crop deleted: {Name}", crop.Name);
            TempData["SuccessMessage"] = $"Crop '{crop.Name}' deleted.";
            return RedirectToAction(nameof(ManageCrops));
        }

        // ════════════════════════════════════════════════════════════════════
        // MANAGE DISEASES
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> ManageDiseases(string? search)
        {
            var query = _context.Diseases.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(d =>
                    d.Name.Contains(search) ||
                    d.ModelLabel.Contains(search));

            var diseases = await query
                .OrderBy(d => d.Name)
                .ToListAsync();

            var model = new ManageDiseasesViewModel
            {
                Diseases = diseases,
                SearchTerm = search ?? string.Empty
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult CreateDisease() =>
            View(new DiseaseFormViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDisease(DiseaseFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            // Ensure ModelLabel is unique
            var labelExists = await _context.Diseases
                .AnyAsync(d => d.ModelLabel.ToLower() ==
                               model.ModelLabel.ToLower());

            if (labelExists)
            {
                ModelState.AddModelError(nameof(model.ModelLabel),
                    "This AI model label is already used by another disease.");
                return View(model);
            }

            var disease = new Disease
            {
                Name = model.Name.Trim(),
                ScientificName = model.ScientificName?.Trim(),
                Description = model.Description?.Trim(),
                ModelLabel = model.ModelLabel.Trim().ToLower(),
                Severity = model.Severity?.Trim(),
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            if (model.ImageFile != null && model.ImageFile.Length > 0)
                disease.ImagePath = await SaveImageAsync(
                    model.ImageFile, "uploads/diseases");

            await _context.Diseases.AddAsync(disease);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Disease created: {Name}", disease.Name);
            TempData["SuccessMessage"] =
                $"Disease '{disease.Name}' created successfully.";
            return RedirectToAction(nameof(ManageDiseases));
        }

        [HttpGet]
        public async Task<IActionResult> EditDisease(int id)
        {
            var disease = await _context.Diseases.FindAsync(id);
            if (disease is null) return NotFound();

            var model = new DiseaseFormViewModel
            {
                Id = disease.Id,
                Name = disease.Name,
                ScientificName = disease.ScientificName,
                Description = disease.Description,
                ModelLabel = disease.ModelLabel,
                Severity = disease.Severity,
                IsActive = disease.IsActive,
                ExistingImagePath = disease.ImagePath
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditDisease(DiseaseFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var disease = await _context.Diseases.FindAsync(model.Id);
            if (disease is null) return NotFound();

            // Ensure ModelLabel is unique (exclude current record)
            var labelExists = await _context.Diseases
                .AnyAsync(d => d.ModelLabel.ToLower() ==
                               model.ModelLabel.ToLower() &&
                               d.Id != model.Id);

            if (labelExists)
            {
                ModelState.AddModelError(nameof(model.ModelLabel),
                    "This AI model label is already used by another disease.");
                return View(model);
            }

            disease.Name = model.Name.Trim();
            disease.ScientificName = model.ScientificName?.Trim();
            disease.Description = model.Description?.Trim();
            disease.ModelLabel = model.ModelLabel.Trim().ToLower();
            disease.Severity = model.Severity?.Trim();
            disease.IsActive = model.IsActive;
            disease.UpdatedAt = DateTime.UtcNow;

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                DeleteFileFromDisk(disease.ImagePath);
                disease.ImagePath = await SaveImageAsync(
                    model.ImageFile, "uploads/diseases");
            }

            _context.Diseases.Update(disease);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Disease updated: {Name}", disease.Name);
            TempData["SuccessMessage"] =
                $"Disease '{disease.Name}' updated successfully.";
            return RedirectToAction(nameof(ManageDiseases));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteDisease(int id)
        {
            var disease = await _context.Diseases.FindAsync(id);
            if (disease is null) return NotFound();

            DeleteFileFromDisk(disease.ImagePath);
            _context.Diseases.Remove(disease);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Disease deleted: {Name}", disease.Name);
            TempData["SuccessMessage"] = $"Disease '{disease.Name}' deleted.";
            return RedirectToAction(nameof(ManageDiseases));
        }

        // ════════════════════════════════════════════════════════════════════
        // MANAGE SYMPTOMS
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> ManageSymptoms(string? search)
        {
            var query = _context.Symptoms.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(s => s.Name.Contains(search));

            var symptoms = await query
                .OrderBy(s => s.Name)
                .ToListAsync();

            var model = new ManageSymptomsViewModel
            {
                Symptoms = symptoms,
                SearchTerm = search ?? string.Empty
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult CreateSymptom() =>
            View(new SymptomFormViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSymptom(SymptomFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var symptom = new Symptom
            {
                Name = model.Name.Trim(),
                Description = model.Description?.Trim(),
                AffectedPart = model.AffectedPart?.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            await _context.Symptoms.AddAsync(symptom);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Symptom created: {Name}", symptom.Name);
            TempData["SuccessMessage"] =
                $"Symptom '{symptom.Name}' created successfully.";
            return RedirectToAction(nameof(ManageSymptoms));
        }

        [HttpGet]
        public async Task<IActionResult> EditSymptom(int id)
        {
            var symptom = await _context.Symptoms.FindAsync(id);
            if (symptom is null) return NotFound();

            var model = new SymptomFormViewModel
            {
                Id = symptom.Id,
                Name = symptom.Name,
                Description = symptom.Description,
                AffectedPart = symptom.AffectedPart
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditSymptom(SymptomFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var symptom = await _context.Symptoms.FindAsync(model.Id);
            if (symptom is null) return NotFound();

            symptom.Name = model.Name.Trim();
            symptom.Description = model.Description?.Trim();
            symptom.AffectedPart = model.AffectedPart?.Trim();

            _context.Symptoms.Update(symptom);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Symptom updated: {Name}", symptom.Name);
            TempData["SuccessMessage"] =
                $"Symptom '{symptom.Name}' updated successfully.";
            return RedirectToAction(nameof(ManageSymptoms));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteSymptom(int id)
        {
            var symptom = await _context.Symptoms.FindAsync(id);
            if (symptom is null) return NotFound();

            _context.Symptoms.Remove(symptom);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Symptom '{symptom.Name}' deleted.";
            return RedirectToAction(nameof(ManageSymptoms));
        }

        // ════════════════════════════════════════════════════════════════════
        // MANAGE TREATMENTS
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> ManageTreatments(string? search)
        {
            var query = _context.Treatments.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(t => t.Name.Contains(search));

            var treatments = await query
                .OrderBy(t => t.Name)
                .ToListAsync();

            var model = new ManageTreatmentsViewModel
            {
                Treatments = treatments,
                SearchTerm = search ?? string.Empty
            };

            return View(model);
        }

        [HttpGet]
        public IActionResult CreateTreatment() =>
            View(new TreatmentFormViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTreatment(
            TreatmentFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var treatment = new Treatment
            {
                Name = model.Name.Trim(),
                Description = model.Description?.Trim(),
                Type = model.Type?.Trim(),
                Dosage = model.Dosage?.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            await _context.Treatments.AddAsync(treatment);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Treatment created: {Name}", treatment.Name);
            TempData["SuccessMessage"] =
                $"Treatment '{treatment.Name}' created successfully.";
            return RedirectToAction(nameof(ManageTreatments));
        }

        [HttpGet]
        public async Task<IActionResult> EditTreatment(int id)
        {
            var treatment = await _context.Treatments.FindAsync(id);
            if (treatment is null) return NotFound();

            var model = new TreatmentFormViewModel
            {
                Id = treatment.Id,
                Name = treatment.Name,
                Description = treatment.Description,
                Type = treatment.Type,
                Dosage = treatment.Dosage
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTreatment(
            TreatmentFormViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var treatment = await _context.Treatments.FindAsync(model.Id);
            if (treatment is null) return NotFound();

            treatment.Name = model.Name.Trim();
            treatment.Description = model.Description?.Trim();
            treatment.Type = model.Type?.Trim();
            treatment.Dosage = model.Dosage?.Trim();

            _context.Treatments.Update(treatment);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Treatment updated: {Name}", treatment.Name);
            TempData["SuccessMessage"] =
                $"Treatment '{treatment.Name}' updated successfully.";
            return RedirectToAction(nameof(ManageTreatments));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTreatment(int id)
        {
            var treatment = await _context.Treatments.FindAsync(id);
            if (treatment is null) return NotFound();

            _context.Treatments.Remove(treatment);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Treatment '{treatment.Name}' deleted.";
            return RedirectToAction(nameof(ManageTreatments));
        }

        // ════════════════════════════════════════════════════════════════════
        // MANAGE ALL REPORTS (Admin view — sees all users)
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        public async Task<IActionResult> ManageReports(
            string? search, int page = 1)
        {
            const int pageSize = 15;

            var query = _context.UserReports
                .Include(r => r.User)
                .Include(r => r.DetectedDisease)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(r =>
                    r.User.FullName.Contains(search) ||
                    r.User.Email!.Contains(search) ||
                    r.PredictedLabel.Contains(search));
            }

            var totalCount = await query.CountAsync();

            var reports = await query
                .OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var model = new ManageReportsViewModel
            {
                Reports = reports,
                SearchTerm = search ?? string.Empty,
                CurrentPage = page,
                TotalPages = (int)Math.Ceiling(
                    totalCount / (double)pageSize),
                TotalCount = totalCount
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReport(int id)
        {
            var report = await _context.UserReports.FindAsync(id);
            if (report is null) return NotFound();

            DeleteFileFromDisk(report.ImagePath);
            _context.UserReports.Remove(report);
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Admin deleted report {ReportId}.", id);
            TempData["SuccessMessage"] = $"Report #{id} deleted.";
            return RedirectToAction(nameof(ManageReports));
        }

        // ════════════════════════════════════════════════════════════════════
        // PRIVATE HELPERS
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Saves an uploaded image to wwwroot/subFolder and returns
        /// the relative web path.
        /// </summary>
        private async Task<string> SaveImageAsync(
            IFormFile file, string subFolder)
        {
            var folder = System.IO.Path.Combine(
                _environment.WebRootPath, subFolder);

            System.IO.Directory.CreateDirectory(folder);

            var uniqueName =
                $"{Guid.NewGuid():N}_{System.IO.Path.GetFileName(file.FileName)}";

            var fullPath = System.IO.Path.Combine(folder, uniqueName);

            await using var stream =
                new System.IO.FileStream(fullPath, System.IO.FileMode.Create);

            await file.CopyToAsync(stream);

            return $"/{subFolder}/{uniqueName}";
        }

        /// <summary>
        /// Deletes a file from disk using its relative web path.
        /// Uses fully qualified System.IO to avoid Controller.File conflict.
        /// </summary>
        private void DeleteFileFromDisk(string? relativeWebPath)
        {
            if (string.IsNullOrWhiteSpace(relativeWebPath))
                return;

            try
            {
                var fullPath = System.IO.Path.Combine(
                    _environment.WebRootPath,
                    relativeWebPath.TrimStart('/'));

                if (System.IO.File.Exists(fullPath))
                    System.IO.File.Delete(fullPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "Could not delete file: {Path}", relativeWebPath);
            }
        }
    }
}