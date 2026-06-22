using NewSCG.Models;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace NewSCG.Models
{
    /// <summary>
    /// A recommended treatment or remedy for one or more crop diseases.
    /// </summary>
    public class Treatment
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(200, MinimumLength = 3)]
        [Display(Name = "Treatment Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        /// <summary>
        /// E.g. Chemical, Biological, Organic, Cultural.
        /// </summary>
        [StringLength(50)]
        [Display(Name = "Treatment Type")]
        public string? Type { get; set; }

        [StringLength(500)]
        [Display(Name = "Dosage / Application Instructions")]
        public string? Dosage { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public virtual ICollection<DiseaseTreatment> DiseaseTreatments { get; set; } = new List<DiseaseTreatment>();
    }
}