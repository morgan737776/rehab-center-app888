namespace RehabCenter.Core.Entities;

/// <summary>
/// Связь услуги с оборудованием (many-to-many)
/// Определяет, какое оборудование необходимо для выполнения услуги
/// </summary>
public class ServiceEquipment : BaseEntity
{
    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    
    public Guid EquipmentId { get; set; }
    public Equipment Equipment { get; set; } = null!;
    
    /// <summary>
    /// Обязательно ли оборудование (true) или опционально (false)
    /// </summary>
    public bool IsRequired { get; set; } = true;
    
    /// <summary>
    /// Количество единиц оборудования, необходимое для услуги
    /// </summary>
    public int Quantity { get; set; } = 1;
    
    /// <summary>
    /// Дата назначения оборудования на услугу
    /// </summary>
    public DateTime AssignedDate { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Дата снятия оборудования с услуги
    /// </summary>
    public DateTime? UnassignedDate { get; set; }
    
    /// <summary>
    /// Примечания
    /// </summary>
    public string? Notes { get; set; }
}

