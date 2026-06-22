using System.ComponentModel.DataAnnotations;

namespace NewSCG.ViewModels
{
    /// <summary>
    /// ViewModel for the Account/Profile view.
    /// Used for both displaying and editing user profile info.
    /// </summary>
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100, MinimumLength = 2)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [StringLength(200)]
        [Display(Name = "Farm Name")]
        public string? FarmName { get; set; }

        [StringLength(150)]
        [Display(Name = "Location / City")]
        public string? Location { get; set; }

        [Display(Name = "Profile Picture")]
        public string? ProfileImagePath { get; set; }

        [Display(Name = "Member Since")]
        public DateTime CreatedAt { get; set; }

        public List<string> Roles { get; set; } = new();

        /// <summary>Display-friendly role string e.g. "Admin, User"</summary>
        public string RolesDisplay => string.Join(", ", Roles);

        /// <summary>True if user has the Admin role.</summary>
        public bool IsAdmin => Roles.Contains("Admin");
    }
}