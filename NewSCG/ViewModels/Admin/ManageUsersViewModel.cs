using NewSCG.Models;

namespace NewSCG.ViewModels.Admin
{
    public class ManageUsersViewModel
    {
        public List<AdminUserItem> Users { get; set; } = new();
        public string SearchTerm { get; set; } = string.Empty;
        public bool HasSearch => !string.IsNullOrWhiteSpace(SearchTerm);
    }

    public class AdminUserItem
    {
        public ApplicationUser User { get; set; } = null!;
        public List<string> Roles { get; set; } = new();
        public string RolesDisplay => string.Join(", ", Roles);
        public bool IsAdmin => Roles.Contains("Admin");
    }
}