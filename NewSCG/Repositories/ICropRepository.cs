using NewSCG.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NewSCG.Repositories
{
    /// <summary>
    /// Contract for all crop data-access operations.
    /// Keeps controllers and services decoupled from EF Core directly.
    /// </summary>
    public interface ICropRepository
    {
        Task<IEnumerable<Crop>> GetAllAsync();
        Task<IEnumerable<Crop>> GetActiveAsync();
        Task<Crop?> GetByIdAsync(int id);
        Task<Crop?> GetByNameAsync(string name);

        /// <summary>Returns crops whose name contains the search term (case-insensitive).</summary>
        Task<IEnumerable<Crop>> SearchAsync(string term);

        Task<Crop> AddAsync(Crop crop);
        Task UpdateAsync(Crop crop);
        Task DeleteAsync(int id);
        Task<bool> ExistsAsync(int id);
    }
}