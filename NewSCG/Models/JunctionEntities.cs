using System.ComponentModel.DataAnnotations.Schema;

namespace NewSCG.Models
{
    /// <summary>Many-to-many: Disease ↔ Symptom</summary>
    public class DiseaseSymptom
    {
        public int DiseaseId { get; set; }
        public int SymptomId { get; set; }

        [ForeignKey(nameof(DiseaseId))]
        public virtual Disease Disease { get; set; } = null!;

        [ForeignKey(nameof(SymptomId))]
        public virtual Symptom Symptom { get; set; } = null!;
    }

    /// <summary>Many-to-many: Disease ↔ Treatment</summary>
    public class DiseaseTreatment
    {
        public int DiseaseId { get; set; }
        public int TreatmentId { get; set; }

        [ForeignKey(nameof(DiseaseId))]
        public virtual Disease Disease { get; set; } = null!;

        [ForeignKey(nameof(TreatmentId))]
        public virtual Treatment Treatment { get; set; } = null!;
    }

    /// <summary>Many-to-many: Crop ↔ Disease</summary>
    public class CropDisease
    {
        public int CropId { get; set; }
        public int DiseaseId { get; set; }

        [ForeignKey(nameof(CropId))]
        public virtual Crop Crop { get; set; } = null!;

        [ForeignKey(nameof(DiseaseId))]
        public virtual Disease Disease { get; set; } = null!;
    }
}