using NewSCG.Models;

namespace NewSCG.ViewModels
{
    public class DiseaseResultViewModel
    {
        // ── Existing AI Prediction fields ───────────────────────
        public string PredictedLabel { get; set; }
            = string.Empty;
        public string ConfidencePercent { get; set; }
            = string.Empty;
        public float ConfidenceValue { get; set; }
        public string ImagePath { get; set; }
            = string.Empty;
        public bool IsHighConfidence { get; set; }
        public Dictionary<string, double> AlternativeScores
        { get; set; } = new();

        // ── Disease from DB ──────────────────────────────────────
        public Disease? DetectedDisease { get; set; }
        public IEnumerable<Symptom> Symptoms { get; set; }
            = Enumerable.Empty<Symptom>();
        public IEnumerable<Treatment> Treatments
        { get; set; }
            = Enumerable.Empty<Treatment>();

        // ── Context ──────────────────────────────────────────────
        public string? CropName { get; set; }
        public string? Region { get; set; }
        public int ReportId { get; set; }

        // ── NEW: Detailed info from Disease model ─────────────────
        public List<string> VisualSymptomsList =>
            DetectedDisease?.GetVisualSymptomsList()
            ?? new List<string>();

        public List<string> TreatmentStepsList =>
            DetectedDisease?.GetTreatmentStepsList()
            ?? new List<string>();

        public List<string> PreventionList =>
            DetectedDisease?.GetPreventionList()
            ?? new List<string>();

        public string? DetailedDescription =>
            DetectedDisease?.DetailedDescription;

        public string? EconomicImpact =>
            DetectedDisease?.EconomicImpact;

        public string? SpreadRate =>
            DetectedDisease?.SpreadRate;

        public string? FavorableConditions =>
            DetectedDisease?.FavorableConditions;

        public string? WhenToConsultExpert =>
            DetectedDisease?.WhenToConsultExpert;

        // ── Computed Helpers ─────────────────────────────────────
        public string DisplayDiseaseName =>
            DetectedDisease?.Name
            ?? FormatLabel(PredictedLabel);

        public bool IsHealthy =>
            PredictedLabel.Equals(
                "healthy",
                StringComparison.OrdinalIgnoreCase);

        public string SeverityBadgeClass =>
            DetectedDisease?.Severity switch
            {
                "Critical" => "badge-danger",
                "High" => "badge-warning",
                "Medium" => "badge-info",
                "Low" => "badge-secondary",
                "None" => "badge-success",
                _ => "badge-secondary"
            };

        public string SpreadRateColor =>
            DetectedDisease?.SpreadRate switch
            {
                "Rapid" => "#e53935",
                "Moderate" => "#f9a825",
                "Slow" => "#2d8a4e",
                _ => "#6c757d"
            };

        private static string FormatLabel(string label)
        {
            if (string.IsNullOrWhiteSpace(label))
                return "Unknown";
            return System.Globalization
                .CultureInfo.CurrentCulture
                .TextInfo
                .ToTitleCase(
                    label.Replace('_', ' ').Trim());
        }
    }
}