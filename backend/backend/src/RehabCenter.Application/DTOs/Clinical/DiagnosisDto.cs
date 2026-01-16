namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для диагноза пациента (Problem List)
/// </summary>
public class DiagnosisDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string ICD10Code { get; set; } = string.Empty;
    public string? ICD10Description { get; set; }
    public string DiagnosisType { get; set; } = string.Empty;
    public DateTime DiagnosisDate { get; set; }
    public string? Notes { get; set; }
    
    // ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    public bool IsChronic { get; set; }
    public bool IsActive { get; set; }
    public DateTime? ResolvedDate { get; set; }
    
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// DTO для добавления проблемы в список проблем
/// </summary>
public class AddProblemToListDto
{
    public string ICD10Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Notes { get; set; }
    public DateTime? DiagnosisDate { get; set; }
}

