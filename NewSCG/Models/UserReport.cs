using NewSCG.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NewSCG.Models
{
    /// <summary>
    /// Stores the full audit trail of each AI prediction made by a user.
    /// </summary>
    public class UserReport
    {
        [Key]
        public int Id { get; set; }

        // ── Foreign Keys ─────────────────────────────────────────────────────

        [Required]
        public string UserId { get; set; } = string.Empty;

        /// <summary>Nullable — prediction may return "Healthy" with no DB disease.</summary>
        public int? DetectedDiseaseId { get; set; }

        // ── Image ────────────────────────────────────────────────────────────

        /// <summary>Relative path to the uploaded image under wwwroot/uploads/.</summary>
        [Required]
        [StringLength(300)]
        public string ImagePath { get; set; } = string.Empty;

        // ── AI Prediction Results ─────────────────────────────────────────────

        /// <summary>Raw label string returned by the ONNX model.</summary>
        [Required]
        [StringLength(150)]
        public string PredictedLabel { get; set; } = string.Empty;

        /// <summary>Confidence score from the model (0.00 – 100.00).</summary>
        [Column(TypeName = "decimal(5,2)")]
        public decimal ConfidenceScore { get; set; }

        /// <summary>Human-readable summary shown to the user.</summary>
        [StringLength(500)]
        public string? RecommendationSummary { get; set; }

        // ── Status & Metadata ────────────────────────────────────────────────

        /// <summary>Pending / Completed / Failed</summary>
        [StringLength(20)]
        public string Status { get; set; } = ReportStatus.Completed;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Optional notes added by the user or admin after prediction.</summary>
        [StringLength(1000)]
        public string? Notes { get; set; }

        // ── Navigation Properties ────────────────────────────────────────────

        [ForeignKey(nameof(UserId))]
        public virtual ApplicationUser User { get; set; } = null!;

        [ForeignKey(nameof(DetectedDiseaseId))]
        public virtual Disease? DetectedDisease { get; set; }
    }

    /// <summary>String constants for UserReport.Status field.</summary>
    public static class ReportStatus
    {
        public const string Pending = "Pending";
        public const string Completed = "Completed";
        public const string Failed = "Failed";
    }
}
