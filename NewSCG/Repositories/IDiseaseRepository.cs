using NewSCG.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NewSCG.Repositories
{
    /// <summary>
    /// Contract for all disease data-access operations,
    /// including eager-loading of symptoms and treatments.
    /// </summary>
    public interface IDiseaseRepository
    {
        Task<IEnumerable<Disease>> GetAllAsync();
        Task<IEnumerable<Disease>> GetActiveAsync();
        Task<Disease?> GetByIdAsync(int id);

        /// <summary>
        /// Loads disease with full Symptoms and Treatments via junction tables.
        /// Used for the Disease Details page.
        /// </summary>
        Task<Disease?> GetByIdWithDetailsAsync(int id);

        /// <summary>
        /// Finds the disease whose ModelLabel matches the AI prediction output.
        /// Critical for mapping ONNX inference results back to the database.
        /// </summary>
        Task<Disease?> GetByModelLabelAsync(string modelLabel);

        Task<IEnumerable<Disease>> SearchAsync(string term);

        Task<Disease> AddAsync(Disease disease);
        Task UpdateAsync(Disease disease);
        Task DeleteAsync(int id);
        Task<bool> ExistsAsync(int id);
    }
}