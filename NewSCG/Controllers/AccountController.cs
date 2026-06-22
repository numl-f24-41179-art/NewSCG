using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NewSCG.Models;
using NewSCG.ViewModels;

namespace NewSCG.Controllers
{
    /// <summary>
    /// Handles user authentication — Register, Login, Logout.
    /// Uses ASP.NET Core Identity for all auth operations.
    /// </summary>
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<AccountController> _logger;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            ILogger<AccountController> logger)
        {
            _userManager = userManager
                ?? throw new ArgumentNullException(nameof(userManager));
            _signInManager = signInManager
                ?? throw new ArgumentNullException(nameof(signInManager));
            _roleManager = roleManager
                ?? throw new ArgumentNullException(nameof(roleManager));
            _logger = logger
                ?? throw new ArgumentNullException(nameof(logger));
        }

        // ════════════════════════════════════════════════════════════════════
        // REGISTER
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register(string? returnUrl = null)
        {
            // Redirect already-logged-in users away from register page
            if (_signInManager.IsSignedIn(User))
                return RedirectToAction("Index", "Report/History");

            var model = new RegisterViewModel { };
            ViewData["ReturnUrl"] = returnUrl;
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
    RegisterViewModel model,
    string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            // ── FIX: Manually validate the terms checkbox ────────────────────
            if (!model.AgreeToTerms)
            {
                ModelState.AddModelError(
                    nameof(model.AgreeToTerms),
                    "You must accept the terms and conditions.");
            }

            if (!ModelState.IsValid)
                return View(model);

            // ── Check if email already exists ───────────────────────────────
            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser is not null)
            {
                ModelState.AddModelError(nameof(model.Email),
                    "An account with this email address already exists.");
                return View(model);
            }

            // ── Create new ApplicationUser ───────────────────────────────────
            var newUser = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName.Trim(),
                FarmName = model.FarmName?.Trim(),
                Location = model.Location?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(
                newUser, model.Password);

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            // ── Assign default "User" role ───────────────────────────────────
            await _userManager.AddToRoleAsync(
                newUser, Data.DbInitializer.UserRole);

            _logger.LogInformation(
                "New user registered: {Email} at {Time}",
                newUser.Email, DateTime.UtcNow);

            // ── Sign in immediately after registration ───────────────────────
            await _signInManager.SignInAsync(newUser, isPersistent: false);

            TempData["SuccessMessage"] =
                $"Welcome to NewSCG, {newUser.FullName}! " +
                $"Your account has been created.";

            return RedirectToLocal(returnUrl);
        }

        // ════════════════════════════════════════════════════════════════════
        // LOGIN
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            // Redirect already-logged-in users
            if (_signInManager.IsSignedIn(User))
                return RedirectToAction("Index", "Home");

            var model = new LoginViewModel { ReturnUrl = returnUrl };
            ViewData["ReturnUrl"] = returnUrl;
            return View(model);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
                return View(model);

            // ── Attempt sign-in ──────────────────────────────────────────────
            var result = await _signInManager.PasswordSignInAsync(
                userName: model.Email,
                password: model.Password,
                isPersistent: model.RememberMe,
                lockoutOnFailure: true      // Increment lockout counter on failure
            );

            if (result.Succeeded)
            {
                var user = await _userManager.FindByEmailAsync(model.Email);

                _logger.LogInformation(
                    "User logged in: {Email} at {Time}",
                    model.Email, DateTime.UtcNow);

                TempData["SuccessMessage"] =
                    $"Welcome back, {user?.FullName ?? "User"}!";

                return RedirectToLocal(returnUrl);
            }

            if (result.IsLockedOut)
            {
                _logger.LogWarning(
                    "Account locked out for: {Email}", model.Email);

                ModelState.AddModelError(string.Empty,
                    "Your account has been locked due to multiple failed login attempts. " +
                    "Please try again after 15 minutes.");

                return View(model);
            }

            if (result.IsNotAllowed)
            {
                ModelState.AddModelError(string.Empty,
                    "Login is not allowed for this account. " +
                    "Please contact support.");

                return View(model);
            }

            // ── Generic failure — do not reveal which field was wrong ────────
            ModelState.AddModelError(string.Empty,
                "Invalid email or password. Please try again.");

            _logger.LogWarning(
                "Failed login attempt for: {Email}", model.Email);

            return View(model);
        }

        // ════════════════════════════════════════════════════════════════════
        // LOGOUT
        // ════════════════════════════════════════════════════════════════════

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var userEmail = User.Identity?.Name ?? "Unknown";

            await _signInManager.SignOutAsync();

            _logger.LogInformation(
                "User logged out: {Email} at {Time}",
                userEmail, DateTime.UtcNow);

            TempData["SuccessMessage"] = "You have been logged out successfully.";

            return RedirectToAction("Index", "Home");
        }

        // ════════════════════════════════════════════════════════════════════
        // ACCESS DENIED
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // ════════════════════════════════════════════════════════════════════
        // PROFILE
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user is null)
            {
                await _signInManager.SignOutAsync();
                return RedirectToAction(nameof(Login));
            }

            var roles = await _userManager.GetRolesAsync(user);

            var model = new ProfileViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                FarmName = user.FarmName,
                Location = user.Location,
                ProfileImagePath = user.ProfileImagePath,
                CreatedAt = user.CreatedAt,
                Roles = roles.ToList()
            };

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);

            if (user is null)
                return RedirectToAction(nameof(Login));

            // ── Update user fields ───────────────────────────────────────────
            user.FullName = model.FullName.Trim();
            user.FarmName = model.FarmName?.Trim();
            user.Location = model.Location?.Trim();

            var updateResult = await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                foreach (var error in updateResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            _logger.LogInformation(
                "Profile updated for user: {Email}", user.Email);

            TempData["SuccessMessage"] = "Your profile has been updated successfully.";

            return RedirectToAction(nameof(Profile));
        }

        // ════════════════════════════════════════════════════════════════════
        // CHANGE PASSWORD
        // ════════════════════════════════════════════════════════════════════

        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var user = await _userManager.GetUserAsync(User);

            if (user is null)
                return RedirectToAction(nameof(Login));

            var changeResult = await _userManager.ChangePasswordAsync(
                user,
                model.CurrentPassword,
                model.NewPassword);

            if (!changeResult.Succeeded)
            {
                foreach (var error in changeResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            // Refresh the sign-in cookie after password change
            await _signInManager.RefreshSignInAsync(user);

            _logger.LogInformation(
                "Password changed for user: {Email}", user.Email);

            TempData["SuccessMessage"] = "Your password has been changed successfully.";

            return RedirectToAction(nameof(Profile));
        }

        // ════════════════════════════════════════════════════════════════════
        // PRIVATE HELPERS
        // ════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Redirects to returnUrl if local, otherwise to Home/Index.
        /// Prevents open redirect attacks.
        /// </summary>
        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }
    }
}