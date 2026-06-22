namespace NewSCG.ViewModels
{
    public class FarmAnalyticsViewModel
    {
        public int TotalAnalyses { get; set; }
        public int HealthyCount { get; set; }
        public int DiseaseCount { get; set; }
        public double HealthScore { get; set; }
        public string HealthGrade { get; set; }
            = "N/A";
        public double AvgConfidence { get; set; }

        public List<MonthlyStatItem> MonthlyStats
        { get; set; } = new();
        public List<DiseaseFrequencyItem> TopDiseases
        { get; set; } = new();
        public List<SeverityItem> SeverityBreakdown
        { get; set; } = new();
        public List<NewSCG.Models.UserReport>
            RecentReports
        { get; set; } = new();
    }

    public class MonthlyStatItem
    {
        public string Month { get; set; } = "";
        public int Total { get; set; }
        public int Healthy { get; set; }
        public int Disease => Total - Healthy;
    }

    public class DiseaseFrequencyItem
    {
        public string Name { get; set; } = "";
        public int Count { get; set; }
        public double AvgConf { get; set; }
    }

    public class SeverityItem
    {
        public string Severity { get; set; } = "";
        public int Count { get; set; }
    }
}