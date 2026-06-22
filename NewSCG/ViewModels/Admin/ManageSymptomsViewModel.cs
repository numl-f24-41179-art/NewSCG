using NewSCG.Models;
using System.ComponentModel.DataAnnotations;

namespace NewSCG.ViewModels.Admin
{
    public class ManageSymptomsViewModel
    {
        public List<Symptom> Symptoms { get; set; } = new();
        public string SearchTerm { get; set; } = string.Empty;
    }

    public class SymptomFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Symptom name is required.")]
        [StringLength(200)]
        [Display(Name = "Symptom Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [StringLength(50)]
        [Display(Name = "Affected Plant Part")]
        public string? AffectedPart { get; set; }

        public bool IsEdit => Id > 0;

        public List<string> PlantPartOptions { get; set; } =
            new() { "Leaf", "Stem", "Root", "Fruit",
                    "Flower", "Seed", "Whole Plant" };
    }
}