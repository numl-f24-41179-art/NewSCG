using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NewSCG.Models
{
    /// <summary>
    /// Represents an agricultural crop tracked in the system.
    /// </summary>
    public class Crop
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100, MinimumLength = 2)]
        [Display(Name = "Crop Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(100)]
        [Display(Name = "Scientific Name")]
        public string? ScientificName { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        [StringLength(50)]
        public string? Season { get; set; }

        [StringLength(100)]
        public string? Region { get; set; }

        /// <summary>Relative path to the crop's representative image.</summary>
        [StringLength(300)]
        public string? ImagePath { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedAt { get; set; }

        // Navigation
        public virtual ICollection<CropDisease> CropDiseases { get; set; } = new List<CropDisease>();
    }
}