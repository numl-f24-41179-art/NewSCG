using System.ComponentModel.DataAnnotations;

namespace NewSCG.ViewModels
{
    /// <summary>
    /// ViewModel for the Account/Login view.
    /// </summary>
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember Me")]
        public bool RememberMe { get; set; }

        /// <summary>
        /// URL to redirect to after successful login.
        /// Prevents open redirect attacks — validated in AccountController.
        /// </summary>
        public string? ReturnUrl { get; set; }
    }
}