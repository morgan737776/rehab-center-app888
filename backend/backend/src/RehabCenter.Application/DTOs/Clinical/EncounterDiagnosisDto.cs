using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для диагноза в рамках Encounter
/// </summary>
public class EncounterDiagnosisDto
{
    public Guid Id { get; set; }
    public Guid EncounterId { get; set; }
    public string ICD10Code { get; set; } = string.Empty;
    public string ICD10Description { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DiagnosisType Type { get; set; }
    public DiagnosisStatus Status { get; set; }
    public bool IsPrimary { get; set; }
    public DateTime DiagnosedDate { get; set; }
    public Guid? DiagnosedByStaffId { get; set; }
    public string? DiagnosedByStaffName { get; set; }
    
    // ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    public Guid? ParentDiagnosisId { get; set; }
    public bool AddToProblemList { get; set; }
    
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO для создания диагноза
/// </summary>
public class CreateEncounterDiagnosisDto
{
    public Guid EncounterId { get; set; }
    public string ICD10Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DiagnosisType Type { get; set; }
    public DiagnosisStatus Status { get; set; } = DiagnosisStatus.Preliminary;
    public bool IsPrimary { get; set; }
    public Guid? DiagnosedByStaffId { get; set; }
    
    // ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// <summary>
    /// ID хронической проблемы из списка проблем (если диагноз создан на основе существующей проблемы)
    /// </summary>
    public Guid? ParentDiagnosisId { get; set; }
    
    /// <summary>
    /// Добавить ли этот диагноз в список хронических проблем пациента
    /// </summary>
    public bool AddToProblemList { get; set; } = false;
}

/// <summary>
/// DTO для обновления диагноза
/// </summary>
public class UpdateEncounterDiagnosisDto
{
    public string? Description { get; set; }
    public DiagnosisStatus? Status { get; set; }
    public bool? IsPrimary { get; set; }
}

