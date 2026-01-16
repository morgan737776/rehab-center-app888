namespace RehabCenter.Core.Entities;

/// <summary>
/// Связь услуги с кабинетом (many-to-many)
/// Определяет, в каких кабинетах можно выполнять данную услугу
/// </summary>
public class ServiceRoom : BaseEntity
{
    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    
    public Guid RoomId { get; set; }
    public Room Room { get; set; } = null!;
    
    /// <summary>
    /// Активна ли связь
    /// </summary>
    public bool IsActive { get; set; } = true;
    
    /// <summary>
    /// Дата назначения кабинета на услугу
    /// </summary>
    public DateTime AssignedDate { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Дата снятия кабинета с услуги
    /// </summary>
    public DateTime? UnassignedDate { get; set; }
    
    /// <summary>
    /// Примечания
    /// </summary>
    public string? Notes { get; set; }
}

