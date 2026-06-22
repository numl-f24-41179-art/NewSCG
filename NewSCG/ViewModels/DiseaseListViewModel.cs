using NewSCG.Models;

namespace NewSCG.ViewModels
{
    /// <summary>
    /// ViewModel for the Disease/Index (library) view.
    /// </summary>
    public class DiseaseListViewModel
    {
        public List<Disease> Diseases { get; set; } = new();
        public string SearchTerm { get; set; } = string.Empty;
        public string SelectedSeverity { get; set; } = string.Empty;
        public int TotalCount { get; set; }

        public bool HasSearched =>
            !string.IsNullOrWhiteSpace(SearchTerm) ||
            !string.IsNullOrWhiteSpace(SelectedSeverity);

        public bool NoResults => HasSearched && TotalCount == 0;

        /// <summary>Severity options for the filter dropdown.</summary>
        public List<string> SeverityOptions { get; set; } =
            new() { "Critical", "High", "Medium", "Low", "None" };
    }
}