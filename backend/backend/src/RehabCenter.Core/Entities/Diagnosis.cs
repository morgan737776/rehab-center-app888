namespace RehabCenter.Core.Entities;

/// <summary>
/// Диагноз пациента
/// </summary>
public class Diagnosis : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    public string ICD10Code { get; set; } = string.Empty;
    public string? ICD10Description { get; set; }
    public string DiagnosisType { get; set; } = string.Empty; // Основной, Сопутствующий и т.д.
    public DateTime DiagnosisDate { get; set; }
    public string? Notes { get; set; }
    
    // Связь со справочником МКБ-10
    public Guid? ICD10ReferenceId { get; set; }
    public ICD10Code? ICD10Reference { get; set; }
    
    // ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// <summary>
    /// Является ли диагноз хронической проблемой (входит в Problem List)
    /// </summary>
    public bool IsChronic { get; set; } = false;
    
    /// <summary>
    /// Активна ли проблема (не разрешена)
    /// </summary>
    public bool IsActive { get; set; } = true;
    
    /// <summary>
    /// Дата разрешения проблемы (если IsActive = false)
    /// </summary>
    public DateTime? ResolvedDate { get; set; }
}


