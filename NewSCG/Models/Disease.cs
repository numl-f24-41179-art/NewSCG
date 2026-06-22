using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace NewSCG.Models
{
    public class Disease
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [StringLength(150)]
        public string? ScientificName { get; set; }

        // Existing short description
        [StringLength(2000)]
        public string? Description { get; set; }

        // ── NEW DETAILED FIELDS ──────────────────────────────────

        /// <summary>
        /// Full paragraph explanation of the disease —
        /// what it is, how it spreads, lifecycle etc.
        /// </summary>
        [StringLength(5000)]
        public string? DetailedDescription { get; set; }

        /// <summary>
        /// Visual symptoms the farmer should look for.
        /// Stored as pipe-separated values.
        /// e.g. "Yellow spots on leaves|Brown lesions|Wilting"
        /// </summary>
        [StringLength(3000)]
        public string? VisualSymptoms { get; set; }

        /// <summary>
        /// Step-by-step treatment instructions.
        /// Stored as pipe-separated values.
        /// </summary>
        [StringLength(5000)]
        public string? TreatmentSteps { get; set; }

        /// <summary>
        /// Prevention methods to avoid future infection.
        /// Pipe-separated.
        /// </summary>
        [StringLength(3000)]
        public string? PreventionMethods { get; set; }

        /// <summary>
        /// How fast the disease spreads.
        /// e.g. "Rapid", "Moderate", "Slow"
        /// </summary>
        [StringLength(50)]
        public string? SpreadRate { get; set; }

        /// <summary>
        /// Estimated crop loss if untreated.
        /// e.g. "20-40% yield loss"
        /// </summary>
        [StringLength(100)]
        public string? EconomicImpact { get; set; }

        /// <summary>
        /// Best season/conditions for disease outbreak.
        /// e.g. "High humidity above 80%, Temp 20-25°C"
        /// </summary>
        [StringLength(500)]
        public string? FavorableConditions { get; set; }

        /// <summary>
        /// When to call an expert.
        /// e.g. "If more than 30% of plants are affected"
        /// </summary>
        /// 


        [StringLength(500)]
        public string? WhenToConsultExpert { get; set; }

        // ── EXISTING FIELDS ──────────────────────────────────────
        [Required]
        [StringLength(100)]
        public string ModelLabel { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Severity { get; set; }

        [StringLength(300)]
        public string? ImagePath { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation
        public virtual ICollection<DiseaseSymptom>
            DiseaseSymptoms
        { get; set; }
                = new List<DiseaseSymptom>();

        public virtual ICollection<DiseaseTreatment>
            DiseaseTreatments
        { get; set; }
                = new List<DiseaseTreatment>();

        public virtual ICollection<CropDisease>
            CropDiseases
        { get; set; }
                = new List<CropDisease>();

        // ── HELPER PROPERTIES ────────────────────────────────────

        /// <summary>
        /// Returns VisualSymptoms as a List.
        /// </summary>
        public List<string> GetVisualSymptomsList()
        {
            if (string.IsNullOrWhiteSpace(VisualSymptoms))
                return new List<string>();
            return VisualSymptoms
                .Split('|', StringSplitOptions
                    .RemoveEmptyEntries)
                .Select(s => s.Trim())
                .ToList();
        }

        /// <summary>
        /// Returns TreatmentSteps as a List.
        /// </summary>
        public List<string> GetTreatmentStepsList()
        {
            if (string.IsNullOrWhiteSpace(TreatmentSteps))
                return new List<string>();
            return TreatmentSteps
                .Split('|', StringSplitOptions
                    .RemoveEmptyEntries)
                .Select(s => s.Trim())
                .ToList();
        }

        /// <summary>
        /// Returns PreventionMethods as a List.
        /// </summary>
        public List<string> GetPreventionList()
        {
            if (string.IsNullOrWhiteSpace(PreventionMethods))
                return new List<string>();
            return PreventionMethods
                .Split('|', StringSplitOptions
                    .RemoveEmptyEntries)
                .Select(s => s.Trim())
                .ToList();
        }
    }
}