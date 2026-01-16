namespace RehabCenter.Core.Entities;

/// <summary>
/// Связь many-to-many между Appointment и Resource
/// Позволяет одному назначению использовать несколько ресурсов
/// </summary>
public class AppointmentResource : BaseEntity
{
    public Guid AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    
    public Guid ResourceId { get; set; }
    public Resource Resource { get; set; } = null!;
    
    /// <summary>
    /// Роль ресурса в назначении (Primary, Secondary, Optional)
    /// </summary>
    public string Role { get; set; } = "Primary"; // Primary, Secondary, Optional
    
    /// <summary>
    /// Время начала использования ресурса (может отличаться от начала назначения)
    /// </summary>
    public DateTime? StartTime { get; set; }
    
    /// <summary>
    /// Время окончания использования ресурса (может отличаться от окончания назначения)
    /// </summary>
    public DateTime? EndTime { get; set; }
    
    /// <summary>
    /// Заметки по использованию ресурса
    /// </summary>
    public string? Notes { get; set; }
}


