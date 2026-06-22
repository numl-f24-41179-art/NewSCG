using System.ComponentModel.DataAnnotations;

namespace NewSCG.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100, MinimumLength = 2,
            ErrorMessage = "Full name must be between 2 and 100 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [StringLength(200, ErrorMessage = "Farm name cannot exceed 200 characters.")]
        [Display(Name = "Farm Name")]
        public string? FarmName { get; set; }

        [StringLength(150, ErrorMessage = "Location cannot exceed 150 characters.")]
        [Display(Name = "Location / City")]
        public string? Location { get; set; }

        [Required(ErrorMessage = "Password is required.")]
        [StringLength(100, MinimumLength = 8,
            ErrorMessage = "Password must be at least 8 characters long.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please confirm your password.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        [Compare(nameof(Password),
            ErrorMessage = "Password and confirmation do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        // ── FIX: Removed [Range(bool)] — validated manually in controller ──
        [Display(Name = "I agree to the Terms and Conditions")]
        public bool AgreeToTerms { get; set; }
    }
}