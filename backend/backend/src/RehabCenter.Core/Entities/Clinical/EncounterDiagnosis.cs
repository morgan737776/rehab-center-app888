using System.ComponentModel.DataAnnotations;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Диагноз, установленный в рамках случая обслуживания (Encounter)
/// </summary>
public class EncounterDiagnosis : BaseEntity
{
    [Required]
    public Guid EncounterId { get; set; }
    public Encounter Encounter { get; set; } = null!;
    
    // Код МКБ-10
    [Required]
    [MaxLength(10)]
    public string ICD10Code { get; set; } = string.Empty;
    
    public ICD10Code? ICD10 { get; set; }
    
    // Описание диагноза (уточнение врача)
    [Required]
    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;
    
    // Тип диагноза
    [Required]
    public DiagnosisType Type { get; set; }
    
    // Статус диагноза
    [Required]
    public DiagnosisStatus Status { get; set; } = DiagnosisStatus.Preliminary;
    
    // Основной диагноз (только один может быть основным)
    public bool IsPrimary { get; set; }
    
    // Дата установления диагноза
    [Required]
    public DateTime DiagnosedDate { get; set; }
    
    // Врач, установивший диагноз
    public Guid? DiagnosedByStaffId { get; set; }
    public Staff? DiagnosedByStaff { get; set; }
    
    // ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// <summary>
    /// Связь с хронической проблемой из списка проблем пациента (Problem List)
    /// Если диагноз создан на основе существующей проблемы, здесь будет ссылка на Diagnosis
    /// </summary>
    public Guid? ParentDiagnosisId { get; set; }
    public Diagnosis? ParentDiagnosis { get; set; }
    
    /// <summary>
    /// Флаг: добавить ли этот диагноз в список хронических проблем пациента
    /// </summary>
    public bool AddToProblemList { get; set; } = false;
    
    // Аудит
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

