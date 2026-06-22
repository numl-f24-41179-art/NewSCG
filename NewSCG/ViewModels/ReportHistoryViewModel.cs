using NewSCG.Models;

namespace NewSCG.ViewModels
{
    /// <summary>
    /// ViewModel for the Report/History view.
    /// Contains paginated report list and summary statistics.
    /// </summary>
    public class ReportHistoryViewModel
    {
        // ── Report List ──────────────────────────────────────────────────────
        public List<UserReport> Reports { get; set; } = new();

        // ── Filters ──────────────────────────────────────────────────────────
        public string StatusFilter { get; set; } = string.Empty;
        public string SearchTerm { get; set; } = string.Empty;

        // ── Pagination ───────────────────────────────────────────────────────
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int TotalCount { get; set; }

        public bool HasPreviousPage => CurrentPage > 1;
        public bool HasNextPage => CurrentPage < TotalPages;

        // ── Summary Stats (dashboard cards) ─────────────────────────────────
        public int TotalReports { get; set; }
        public int HealthyCount { get; set; }
        public int DiseaseCount { get; set; }
        public decimal AvgConfidence { get; set; }

        // ── Computed Helpers ─────────────────────────────────────────────────
        public bool HasReports => TotalReports > 0;
        public bool HasFiltered => !string.IsNullOrWhiteSpace(StatusFilter)
                                || !string.IsNullOrWhiteSpace(SearchTerm);

        /// <summary>Status options for the filter dropdown.</summary>
        public List<string> StatusOptions { get; set; } =
            new() { "Completed", "Pending", "Failed" };
    }
}