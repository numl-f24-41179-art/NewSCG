using Microsoft.EntityFrameworkCore;
using NewSCG.Data;
using NewSCG.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace NewSCG.Repositories
{
    /// <summary>
    /// EF Core implementation of IDiseaseRepository.
    /// Uses explicit .Include() chains to avoid N+1 query problems.
    /// </summary>
    public class DiseaseRepository : IDiseaseRepository
    {
        private readonly ApplicationDbContext _context;

        public DiseaseRepository(ApplicationDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <inheritdoc />
        public async Task<IEnumerable<Disease>> GetAllAsync()
        {
            return await _context.Diseases
                .AsNoTracking()
                .OrderBy(d => d.Name)
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<IEnumerable<Disease>> GetActiveAsync()
        {
            return await _context.Diseases
                .AsNoTracking()
                .Where(d => d.IsActive)
                .OrderBy(d => d.Name)
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<Disease?> GetByIdAsync(int id)
        {
            return await _context.Diseases
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        /// <inheritdoc />
        public async Task<Disease?> GetByIdWithDetailsAsync(int id)
        {
            return await _context.Diseases
                .AsNoTracking()
                .Include(d => d.DiseaseSymptoms)
                    .ThenInclude(ds => ds.Symptom)
                .Include(d => d.DiseaseTreatments)
                    .ThenInclude(dt => dt.Treatment)
                .Include(d => d.CropDiseases)
                    .ThenInclude(cd => cd.Crop)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        /// <inheritdoc />
        public async Task<Disease?> GetByModelLabelAsync(string modelLabel)
        {
            if (string.IsNullOrWhiteSpace(modelLabel))
                return null;

            // Case-insensitive match against the ONNX label mapping
            return await _context.Diseases
                .AsNoTracking()
                .Include(d => d.DiseaseSymptoms)
                    .ThenInclude(ds => ds.Symptom)
                .Include(d => d.DiseaseTreatments)
                    .ThenInclude(dt => dt.Treatment)
                .FirstOrDefaultAsync(d =>
                    d.ModelLabel.ToLower() == modelLabel.ToLower());
        }

        /// <inheritdoc />
        public async Task<IEnumerable<Disease>> SearchAsync(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
                return await GetActiveAsync();

            string lower = term.Trim().ToLower();

            return await _context.Diseases
                .AsNoTracking()
                .Where(d => d.IsActive &&
                           (d.Name.ToLower().Contains(lower) ||
                            (d.ScientificName != null && d.ScientificName.ToLower().Contains(lower)) ||
                            (d.Description != null && d.Description.ToLower().Contains(lower))))
                .OrderBy(d => d.Name)
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<Disease> AddAsync(Disease disease)
        {
            disease.CreatedAt = DateTime.UtcNow;
            await _context.Diseases.AddAsync(disease);
            await _context.SaveChangesAsync();
            return disease;
        }

        /// <inheritdoc />
        public async Task UpdateAsync(Disease disease)
        {
            disease.UpdatedAt = DateTime.UtcNow;
            _context.Diseases.Update(disease);
            await _context.SaveChangesAsync();
        }

        /// <inheritdoc />
        public async Task DeleteAsync(int id)
        {
            var disease = await _context.Diseases.FindAsync(id);
            if (disease is not null)
            {
                _context.Diseases.Remove(disease);
                await _context.SaveChangesAsync();
            }
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync(int id)
        {
            return await _context.Diseases.AnyAsync(d => d.Id == id);
        }
    }
}