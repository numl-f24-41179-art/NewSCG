using NewSCG.Models;
using System.ComponentModel.DataAnnotations;

namespace NewSCG.ViewModels.Admin
{
    public class ManageTreatmentsViewModel
    {
        public List<Treatment> Treatments { get; set; } = new();
        public string SearchTerm { get; set; } = string.Empty;
    }

    public class TreatmentFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Treatment name is required.")]
        [StringLength(200)]
        [Display(Name = "Treatment Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(2000)]
        public string? Description { get; set; }

        [StringLength(50)]
        [Display(Name = "Treatment Type")]
        public string? Type { get; set; }

        [StringLength(500)]
        [Display(Name = "Dosage / Application")]
        public string? Dosage { get; set; }

        public bool IsEdit => Id > 0;

        public List<string> TypeOptions { get; set; } =
            new() { "Chemical", "Biological",
                    "Organic", "Cultural", "Mechanical" };
    }
}