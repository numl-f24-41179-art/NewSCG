using Microsoft.AspNetCore.Http;
using NewSCG.Models;
using System.ComponentModel.DataAnnotations;

namespace NewSCG.ViewModels.Admin
{
    public class ManageDiseasesViewModel
    {
        public List<Disease> Diseases { get; set; } = new();
        public string SearchTerm { get; set; } = string.Empty;
    }

    public class DiseaseFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Disease name is required.")]
        [StringLength(150)]
        [Display(Name = "Disease Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(150)]
        [Display(Name = "Scientific Name")]
        public string? ScientificName { get; set; }

        [StringLength(2000)]
        public string? Description { get; set; }

        [Required(ErrorMessage = "AI Model Label is required.")]
        [StringLength(100)]
        [Display(Name = "AI Model Label")]
        public string ModelLabel { get; set; } = string.Empty;

        [StringLength(50)]
        [Display(Name = "Severity")]
        public string? Severity { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Disease Image")]
        public IFormFile? ImageFile { get; set; }

        public string? ExistingImagePath { get; set; }

        public bool IsEdit => Id > 0;

        public List<string> SeverityOptions { get; set; } =
            new() { "Critical", "High", "Medium", "Low", "None" };
    }
}