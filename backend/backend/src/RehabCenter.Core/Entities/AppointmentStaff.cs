namespace RehabCenter.Core.Entities;

/// <summary>
/// Связь many-to-many между Appointment и Staff
/// Позволяет одному назначению иметь несколько сотрудников (для групповых занятий, комиссий)
/// </summary>
public class AppointmentStaff : BaseEntity
{
    public Guid AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    /// <summary>
    /// Роль сотрудника в назначении (Primary, Secondary, Assistant, Observer)
    /// Primary - основной исполнитель
    /// Secondary - второй исполнитель
    /// Assistant - помощник/ассистент
    /// Observer - наблюдатель (например, на комиссии)
    /// </summary>
    public string Role { get; set; } = "Primary"; // Primary, Secondary, Assistant, Observer
    
    /// <summary>
    /// Является ли этот сотрудник основным (для обратной совместимости)
    /// </summary>
    public bool IsPrimary { get; set; } = false;
    
    /// <summary>
    /// Заметки по участию сотрудника в назначении
    /// </summary>
    public string? Notes { get; set; }
}

