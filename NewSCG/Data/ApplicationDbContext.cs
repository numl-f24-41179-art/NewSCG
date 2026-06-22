using System;
using Microsoft.EntityFrameworkCore.SqlServer;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using NewSCG.Models;

namespace NewSCG.Data
{
    /// <summary>
    /// Main database context for SmartCropGuardian.
    /// Inherits from IdentityDbContext to support ASP.NET Core Identity.
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        // Core domain tables
        public DbSet<Crop> Crops { get; set; }
        public DbSet<Disease> Diseases { get; set; }
        public DbSet<Symptom> Symptoms { get; set; }
        public DbSet<Treatment> Treatments { get; set; }
        public DbSet<UserReport> UserReports { get; set; }

        // Junction / relationship tables
        public DbSet<DiseaseSymptom> DiseaseSymptoms { get; set; }
        public DbSet<DiseaseTreatment> DiseaseTreatments { get; set; }
        public DbSet<CropDisease> CropDiseases { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // ── Composite keys for junction tables ──────────────────────────

            builder.Entity<DiseaseSymptom>()
                .HasKey(ds => new { ds.DiseaseId, ds.SymptomId });

            builder.Entity<DiseaseTreatment>()
                .HasKey(dt => new { dt.DiseaseId, dt.TreatmentId });

            builder.Entity<CropDisease>()
                .HasKey(cd => new { cd.CropId, cd.DiseaseId });

            // ── DiseaseSymptom relationships ─────────────────────────────────

            builder.Entity<DiseaseSymptom>()
                .HasOne(ds => ds.Disease)
                .WithMany(d => d.DiseaseSymptoms)
                .HasForeignKey(ds => ds.DiseaseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<DiseaseSymptom>()
                .HasOne(ds => ds.Symptom)
                .WithMany(s => s.DiseaseSymptoms)
                .HasForeignKey(ds => ds.SymptomId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── DiseaseTreatment relationships ───────────────────────────────

            builder.Entity<DiseaseTreatment>()
                .HasOne(dt => dt.Disease)
                .WithMany(d => d.DiseaseTreatments)
                .HasForeignKey(dt => dt.DiseaseId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<DiseaseTreatment>()
                .HasOne(dt => dt.Treatment)
                .WithMany(t => t.DiseaseTreatments)
                .HasForeignKey(dt => dt.TreatmentId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── CropDisease relationships ────────────────────────────────────

            builder.Entity<CropDisease>()
                .HasOne(cd => cd.Crop)
                .WithMany(c => c.CropDiseases)
                .HasForeignKey(cd => cd.CropId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<CropDisease>()
                .HasOne(cd => cd.Disease)
                .WithMany(d => d.CropDiseases)
                .HasForeignKey(cd => cd.DiseaseId)
                .OnDelete(DeleteBehavior.Cascade);

            // ── UserReport relationships ─────────────────────────────────────

            builder.Entity<UserReport>()
                .HasOne(ur => ur.User)
                .WithMany(u => u.UserReports)
                .HasForeignKey(ur => ur.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<UserReport>()
                .HasOne(ur => ur.DetectedDisease)
                .WithMany()
                .HasForeignKey(ur => ur.DetectedDiseaseId)
                .OnDelete(DeleteBehavior.SetNull);

            // ── Indexes for performance ──────────────────────────────────────

            builder.Entity<Crop>()
                .HasIndex(c => c.Name)
                .IsUnique();

            builder.Entity<Disease>()
                .HasIndex(d => d.Name)
                .IsUnique();

            builder.Entity<UserReport>()
                .HasIndex(ur => ur.UserId);

            builder.Entity<UserReport>()
                .HasIndex(ur => ur.CreatedAt);

            // ── Decimal precision ────────────────────────────────────────────

            builder.Entity<UserReport>()
                .Property(ur => ur.ConfidenceScore)
                .HasPrecision(5, 2);
        }
    }
}