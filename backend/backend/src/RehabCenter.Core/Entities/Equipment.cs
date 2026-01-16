using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Оборудование реабилитационного центра
/// </summary>
public class Equipment : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public string? Manufacturer { get; set; }
    public string? Description { get; set; }
    
    // Даты
    public DateTime? PurchaseDate { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public DateTime? NextMaintenanceDate { get; set; }
    public DateTime? WarrantyExpiryDate { get; set; }
    
    // Статус
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Available;
    public bool IsActive { get; set; } = true;
    
    // Расположение
    public string? Location { get; set; }
    public Guid? RoomId { get; set; } // Текущее расположение (опционально)
    public Room? Room { get; set; }
    
    // Связь с Resource для обратной совместимости
    public Guid? ResourceId { get; set; }
    public Resource? Resource { get; set; }
    
    // Навигационные свойства
    public ICollection<RoomEquipment> RoomEquipments { get; set; } = new List<RoomEquipment>();
    public ICollection<StaffEquipment> StaffEquipments { get; set; } = new List<StaffEquipment>();
    
    // Связи с услугами
    public ICollection<ServiceEquipment> ServiceEquipments { get; set; } = new List<ServiceEquipment>();
}

/// <summary>
/// Статус оборудования
/// </summary>
public enum EquipmentStatus
{
    Available = 1,      // Доступно
    InUse = 2,         // В использовании
    Maintenance = 3,  // На обслуживании
    Unavailable = 4    // Недоступно
}

