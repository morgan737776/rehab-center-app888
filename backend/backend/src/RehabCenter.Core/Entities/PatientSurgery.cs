namespace RehabCenter.Core.Entities;

/// <summary>
/// История операций пациента
/// </summary>
public class PatientSurgery : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    /// <summary>
    /// Дата операции
    /// </summary>
    public DateTime SurgeryDate { get; set; }
    
    /// <summary>
    /// Тип операции
    /// </summary>
    public string SurgeryType { get; set; } = string.Empty;
    
    /// <summary>
    /// Лечебное учреждение
    /// </summary>
    public string MedicalInstitution { get; set; } = string.Empty;
    
    /// <summary>
    /// Хирург
    /// </summary>
    public string? Surgeon { get; set; }
    
    /// <summary>
    /// Показания к операции
    /// </summary>
    public string Indication { get; set; } = string.Empty;
    
    /// <summary>
    /// Результат операции
    /// </summary>
    public string? Outcome { get; set; }
    
    /// <summary>
    /// Осложнения (если были)
    /// </summary>
    public string? Complications { get; set; }
    
    /// <summary>
    /// Примечания
    /// </summary>
    public string? Notes { get; set; }
}



