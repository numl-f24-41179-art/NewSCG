using NewSCG.Models;
using NewSCG.Repositories;

namespace NewSCG.Services
{
    /// <summary>
    /// Concrete implementation of IDiseaseService.
    /// Delegates data access to IDiseaseRepository (separation of concerns).
    /// </summary>
    public class DiseaseService : IDiseaseService
    {
        private readonly IDiseaseRepository _diseaseRepository;
        private readonly ILogger<DiseaseService> _logger;

        public DiseaseService(
            IDiseaseRepository diseaseRepository,
            ILogger<DiseaseService> logger)
        {
            _diseaseRepository = diseaseRepository
                ?? throw new ArgumentNullException(nameof(diseaseRepository));
            _logger = logger
                ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<IEnumerable<Disease>> GetAllDiseasesAsync()
        {
            return await _diseaseRepository.GetAllAsync();
        }

        public async Task<IEnumerable<Disease>> GetActiveDiseasesAsync()
        {
            return await _diseaseRepository.GetActiveAsync();
        }

        public async Task<Disease?> GetDiseaseByIdAsync(int id)
        {
            return await _diseaseRepository.GetByIdAsync(id);
        }

        public async Task<Disease?> GetDiseaseWithDetailsAsync(int id)
        {
            return await _diseaseRepository.GetByIdWithDetailsAsync(id);
        }

        public async Task<Disease?> GetDiseaseByModelLabelAsync(string modelLabel)
        {
            if (string.IsNullOrWhiteSpace(modelLabel))
            {
                _logger.LogWarning("GetDiseaseByModelLabelAsync called with empty label.");
                return null;
            }

            return await _diseaseRepository.GetByModelLabelAsync(modelLabel);
        }

        public async Task<IEnumerable<Disease>> SearchDiseasesAsync(string term)
        {
            return await _diseaseRepository.SearchAsync(term);
        }

        public async Task<Disease> CreateDiseaseAsync(Disease disease)
        {
            ArgumentNullException.ThrowIfNull(disease);
            _logger.LogInformation("Creating new disease: {DiseaseName}", disease.Name);
            return await _diseaseRepository.AddAsync(disease);
        }

        public async Task UpdateDiseaseAsync(Disease disease)
        {
            ArgumentNullException.ThrowIfNull(disease);
            _logger.LogInformation("Updating disease ID: {DiseaseId}", disease.Id);
            await _diseaseRepository.UpdateAsync(disease);
        }

        public async Task DeleteDiseaseAsync(int id)
        {
            _logger.LogInformation("Deleting disease ID: {DiseaseId}", id);
            await _diseaseRepository.DeleteAsync(id);
        }
    }
}