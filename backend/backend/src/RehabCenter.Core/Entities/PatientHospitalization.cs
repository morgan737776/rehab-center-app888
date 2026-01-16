namespace RehabCenter.Core.Entities;

/// <summary>
/// История госпитализаций пациента
/// </summary>
public class PatientHospitalization : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    /// <summary>
    /// Дата поступления
    /// </summary>
    public DateTime AdmissionDate { get; set; }
    
    /// <summary>
    /// Дата выписки
    /// </summary>
    public DateTime? DischargeDate { get; set; }
    
    /// <summary>
    /// Лечебное учреждение
    /// </summary>
    public string MedicalInstitution { get; set; } = string.Empty;
    
    /// <summary>
    /// Отделение
    /// </summary>
    public string? Department { get; set; }
    
    /// <summary>
    /// Причина госпитализации
    /// </summary>
    public string Reason { get; set; } = string.Empty;
    
    /// <summary>
    /// Диагноз при поступлении
    /// </summary>
    public string? AdmissionDiagnosis { get; set; }
    
    /// <summary>
    /// Диагноз при выписке
    /// </summary>
    public string? DischargeDiagnosis { get; set; }
    
    /// <summary>
    /// Проведенное лечение
    /// </summary>
    public string? Treatment { get; set; }
    
    /// <summary>
    /// Результат лечения
    /// </summary>
    public string? Outcome { get; set; }
    
    /// <summary>
    /// Примечания
    /// </summary>
    public string? Notes { get; set; }
}



