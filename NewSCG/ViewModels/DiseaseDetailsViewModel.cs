using NewSCG.Models;

namespace NewSCG.ViewModels
{
    /// <summary>
    /// ViewModel for the Disease/Details view.
    /// Full disease info with related symptoms, treatments, and crops.
    /// </summary>
    public class DiseaseDetailsViewModel
    {
        public Disease Disease { get; set; } = null!;
        public List<Symptom> Symptoms { get; set; } = new();
        public List<Treatment> Treatments { get; set; } = new();
        public List<Crop> AffectedCrops { get; set; } = new();

        /// <summary>CSS badge class for severity display.</summary>
        public string SeverityBadgeClass => Disease.Severity switch
        {
            "Critical" => "badge bg-danger",
            "High" => "badge bg-warning text-dark",
            "Medium" => "badge bg-info text-dark",
            "Low" => "badge bg-secondary",
            "None" => "badge bg-success",
            _ => "badge bg-secondary"
        };

        public bool HasSymptoms => Symptoms.Count > 0;
        public bool HasTreatments => Treatments.Count > 0;
        public bool HasCrops => AffectedCrops.Count > 0;
    }
}