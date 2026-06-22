using Microsoft.AspNetCore.Identity;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace NewSCG.Models
{
    /// <summary>
    /// Extends ASP.NET Core Identity user with farm-specific profile fields.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(200)]
        public string? FarmName { get; set; }

        [StringLength(150)]
        public string? Location { get; set; }

        /// <summary>Profile picture stored as relative path under wwwroot/uploads/.</summary>
        [StringLength(300)]
        public string? ProfileImagePath { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        // Navigation
        public virtual ICollection<UserReport> UserReports { get; set; } = new List<UserReport>();
    }
}