using NewSCG.Models;

namespace NewSCG.Services
{
    /// <summary>
    /// Business logic contract for disease-related operations.
    /// Sits between controllers and the DiseaseRepository.
    /// </summary>
    public interface IDiseaseService
    {
        Task<IEnumerable<Disease>> GetAllDiseasesAsync();
        Task<IEnumerable<Disease>> GetActiveDiseasesAsync();
        Task<Disease?> GetDiseaseByIdAsync(int id);
        Task<Disease?> GetDiseaseWithDetailsAsync(int id);
        Task<Disease?> GetDiseaseByModelLabelAsync(string modelLabel);
        Task<IEnumerable<Disease>> SearchDiseasesAsync(string term);
        Task<Disease> CreateDiseaseAsync(Disease disease);
        Task UpdateDiseaseAsync(Disease disease);
        Task DeleteDiseaseAsync(int id);
    }
}