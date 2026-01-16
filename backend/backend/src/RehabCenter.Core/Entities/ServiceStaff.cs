namespace RehabCenter.Core.Entities;

/// <summary>
/// Связь услуги с сотрудником (many-to-many)
/// Определяет, какие сотрудники имеют право выполнять данную услугу
/// </summary>
public class ServiceStaff : BaseEntity
{
    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    /// <summary>
    /// Активен ли сотрудник для выполнения этой услуги
    /// </summary>
    public bool IsActive { get; set; } = true;
    
    /// <summary>
    /// Дата назначения сотрудника на услугу
    /// </summary>
    public DateTime AssignedDate { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Дата снятия с услуги
    /// </summary>
    public DateTime? UnassignedDate { get; set; }
    
    /// <summary>
    /// Примечания
    /// </summary>
    public string? Notes { get; set; }
}

