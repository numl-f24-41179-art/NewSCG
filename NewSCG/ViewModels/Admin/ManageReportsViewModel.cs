using NewSCG.Models;

namespace NewSCG.ViewModels.Admin
{
    public class ManageReportsViewModel
    {
        public List<UserReport> Reports { get; set; } = new();
        public string SearchTerm { get; set; } = string.Empty;
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int TotalCount { get; set; }
        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;
    }
}