using NewSCG.Models;

namespace NewSCG.ViewModels.Admin
{
    /// <summary>ViewModel for the Admin Dashboard page.</summary>
    public class AdminDashboardViewModel
    {
        // ── System Counts ────────────────────────────────────────────────────
        public int TotalUsers { get; set; }
        public int TotalCrops { get; set; }
        public int TotalDiseases { get; set; }
        public int TotalSymptoms { get; set; }
        public int TotalTreatments { get; set; }
        public int TotalReports { get; set; }
        public int ReportsThisMonth { get; set; }
        public double AvgConfidence { get; set; }

        // ── Recent Data ──────────────────────────────────────────────────────
        public List<UserReport> RecentReports { get; set; } = new();
        public List<ApplicationUser> RecentUsers { get; set; } = new();
        public List<DiseaseStatItem> TopDiseases { get; set; } = new();
    }

    /// <summary>Single row in the Top Diseases chart.</summary>
    public class DiseaseStatItem
    {
        public string DiseaseName { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}