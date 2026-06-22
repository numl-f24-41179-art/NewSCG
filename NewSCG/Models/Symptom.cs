using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace NewSCG.Models
{
    /// <summary>
    /// A visual or physical symptom that may be associated with one or more diseases.
    /// </summary>
    public class Symptom
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(200, MinimumLength = 3)]
        [Display(Name = "Symptom Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        /// <summary>
        /// Body part of the plant affected: Leaf, Stem, Root, Fruit, etc.
        /// </summary>
        [StringLength(50)]
        [Display(Name = "Affected Plant Part")]
        public string? AffectedPart { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Navigation
        public virtual ICollection<DiseaseSymptom> DiseaseSymptoms { get; set; } = new List<DiseaseSymptom>();
    }
}