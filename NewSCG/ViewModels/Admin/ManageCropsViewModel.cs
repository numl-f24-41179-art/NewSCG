using Microsoft.AspNetCore.Http;
using NewSCG.Models;
using System.ComponentModel.DataAnnotations;

namespace NewSCG.ViewModels.Admin
{
    public class ManageCropsViewModel
    {
        public List<Crop> Crops { get; set; } = new();
        public string SearchTerm { get; set; } = string.Empty;
    }

    public class CropFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Crop name is required.")]
        [StringLength(100)]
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

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Crop Image")]
        public IFormFile? ImageFile { get; set; }

        public string? ExistingImagePath { get; set; }

        public bool IsEdit => Id > 0;
    }
}