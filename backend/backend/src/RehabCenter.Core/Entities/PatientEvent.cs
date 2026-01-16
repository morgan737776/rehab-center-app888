using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// События в жизни пациента (падения, обострения, госпитализации)
/// </summary>
public class PatientEvent : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    /// <summary>
    /// Тип события
    /// </summary>
    public EventType EventType { get; set; }
    
    /// <summary>
    /// Дата и время события
    /// </summary>
    public DateTime EventDate { get; set; }
    
    /// <summary>
    /// Описание события
    /// </summary>
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// Место события
    /// </summary>
    public string? Location { get; set; }
    
    /// <summary>
    /// Последствия
    /// </summary>
    public string? Consequences { get; set; }
    
    /// <summary>
    /// Принятые меры
    /// </summary>
    public string? ActionsTaken { get; set; }
    
    /// <summary>
    /// Зарегистрировал (ID сотрудника)
    /// </summary>
    public Guid? ReportedByStaffId { get; set; }
    
    /// <summary>
    /// Примечания
    /// </summary>
    public string? Notes { get; set; }
}



