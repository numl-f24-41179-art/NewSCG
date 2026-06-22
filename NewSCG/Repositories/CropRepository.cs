using Microsoft.EntityFrameworkCore;
using NewSCG.Data;
using NewSCG.Models;
using NewSCG.Repositories;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NewSCG.Repositories
{
    /// <summary>
    /// EF Core implementation of ICropRepository.
    /// All queries are async to avoid blocking the request thread.
    /// </summary>
    public class CropRepository : ICropRepository
    {
        private readonly ApplicationDbContext _context;

        public CropRepository(ApplicationDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <inheritdoc />
        public async Task<IEnumerable<Crop>> GetAllAsync()
        {
            return await _context.Crops
                .AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<IEnumerable<Crop>> GetActiveAsync()
        {
            return await _context.Crops
                .AsNoTracking()
                .Where(c => c.IsActive)
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<Crop?> GetByIdAsync(int id)
        {
            return await _context.Crops
                .AsNoTracking()
                .Include(c => c.CropDiseases)
                    .ThenInclude(cd => cd.Disease)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        /// <inheritdoc />
        public async Task<Crop?> GetByNameAsync(string name)
        {
            return await _context.Crops
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Name.ToLower() == name.ToLower());
        }

        /// <inheritdoc />
        public async Task<IEnumerable<Crop>> SearchAsync(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
                return await GetActiveAsync();

            string lower = term.Trim().ToLower();

            return await _context.Crops
                .AsNoTracking()
                .Where(c => c.IsActive &&
                           (c.Name.ToLower().Contains(lower) ||
                            (c.ScientificName != null && c.ScientificName.ToLower().Contains(lower)) ||
                            (c.Region != null && c.Region.ToLower().Contains(lower))))
                .OrderBy(c => c.Name)
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<Crop> AddAsync(Crop crop)
        {
            crop.CreatedAt = DateTime.UtcNow;
            await _context.Crops.AddAsync(crop);
            await _context.SaveChangesAsync();
            return crop;
        }

        /// <inheritdoc />
        public async Task UpdateAsync(Crop crop)
        {
            crop.UpdatedAt = DateTime.UtcNow;
            _context.Crops.Update(crop);
            await _context.SaveChangesAsync();
        }

        /// <inheritdoc />
        public async Task DeleteAsync(int id)
        {
            var crop = await _context.Crops.FindAsync(id);
            if (crop is not null)
            {
                _context.Crops.Remove(crop);
                await _context.SaveChangesAsync();
            }
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.Crops.AnyAsync(c => c.Id == id);
        }
    }
}