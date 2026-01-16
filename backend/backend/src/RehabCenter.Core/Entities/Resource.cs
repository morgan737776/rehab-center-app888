using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Ресурс реабилитационного центра (оборудование, помещения, сотрудники как ресурсы)
/// </summary>
public class Resource : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// Тип ресурса (Staff, Room, Equipment)
    /// </summary>
    public ResourceType ResourceType { get; set; }
    
    /// <summary>
    /// Ссылка на конкретную сущность (StaffId, RoomId, или null для Equipment)
    /// </summary>
    public Guid? EntityId { get; set; }
    
    public int Capacity { get; set; } = 1;
    
    /// <summary>
    /// Статус доступности ресурса
    /// </summary>
    public ResourceAvailabilityStatus AvailabilityStatus { get; set; } = ResourceAvailabilityStatus.Available;
    
    public string? Location { get; set; }
    public string? Description { get; set; }
    
    // Характеристики оборудования
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public string? Manufacturer { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public DateTime? NextMaintenanceDate { get; set; }
    
    // Для кабинетов
    public string? Floor { get; set; }
    public string? Building { get; set; }
    public decimal? Area { get; set; }
    
    // График работы/доступности (JSON)
    public string? WorkScheduleJson { get; set; }
    
    // Требования для использования (JSON массив квалификаций/специализаций)
    public string? RequiredQualificationsJson { get; set; }
    
    // Связь с услугами, для которых подходит этот ресурс (JSON массив ServiceId)
    public string? CompatibleServiceIdsJson { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    // Навигационные свойства
    public ICollection<AppointmentResource> AppointmentResources { get; set; } = new List<AppointmentResource>();
    
    // Для обратной совместимости
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}


