using NewSCG.Models;

namespace NewSCG.ViewModels
{
    /// <summary>
    /// ViewModel for the Crop/Search view.
    /// Holds the search term and the resulting crop list.
    /// </summary>
    public class CropSearchViewModel
    {
        public string SearchTerm { get; set; } = string.Empty;
        public List<Crop> Results { get; set; } = new();
        public int ResultCount { get; set; }

        /// <summary>True when a search has been performed.</summary>
        public bool HasSearched => !string.IsNullOrWhiteSpace(SearchTerm);

        /// <summary>True when search returned no results.</summary>
        public bool NoResults => HasSearched && ResultCount == 0;
    }
}