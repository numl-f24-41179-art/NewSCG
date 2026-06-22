using NewSCG.Models;

namespace NewSCG.ViewModels
{
    /// <summary>
    /// ViewModel for the Report/Details view.
    /// Full report info with disease, symptoms, and treatments.
    /// </summary>
    public class ReportDetailsViewModel
    {
        public UserReport Report { get; set; } = null!;
        public Disease? DetectedDisease { get; set; }
        public List<Symptom> Symptoms { get; set; } = new();
        public List<Treatment> Treatments { get; set; } = new();
        public bool IsHealthy { get; set; }
        public string ConfidencePercent { get; set; } = string.Empty;

        // ── Computed Helpers ─────────────────────────────────────────────────

        public bool HasNotes => !string.IsNullOrWhiteSpace(Report.Notes);
        public bool HasSymptoms => Symptoms.Count > 0;
        public bool HasTreatments => Treatments.Count > 0;

        /// <summary>CSS badge class based on report status.</summary>
        public string StatusBadgeClass => Report.Status switch
        {
            ReportStatus.Completed => "badge bg-success",
            ReportStatus.Pending => "badge bg-warning text-dark",
            ReportStatus.Failed => "badge bg-danger",
            _ => "badge bg-secondary"
        };

        /// <summary>CSS badge class based on disease severity.</summary>
        public string SeverityBadgeClass => DetectedDisease?.Severity switch
        {
            "Critical" => "badge bg-danger",
            "High" => "badge bg-warning text-dark",
            "Medium" => "badge bg-info text-dark",
            "Low" => "badge bg-secondary",
            "None" => "badge bg-success",
            _ => "badge bg-secondary"
        };
    }
}