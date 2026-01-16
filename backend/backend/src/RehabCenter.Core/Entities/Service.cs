using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Услуга/Процедура реабилитации
/// </summary>
public class Service : BaseEntity
{
    /// <summary>
    /// Код услуги (например, "MASSAGE_CHILD", "PHYSIO_MAGNET")
    /// </summary>
    public string Code { get; set; } = string.Empty;
    
    /// <summary>
    /// Название услуги
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// Категория услуги
    /// </summary>
    public ServiceCategory Category { get; set; } = ServiceCategory.Procedure;
    
    /// <summary>
    /// Описание услуги
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// Длительность в минутах
    /// </summary>
    public int DurationMinutes { get; set; }
    
    /// <summary>
    /// Требуемая квалификация
    /// </summary>
    public string? RequiredQualification { get; set; }
    
    /// <summary>
    /// Цена услуги
    /// </summary>
    public decimal? Price { get; set; }
    
    /// <summary>
    /// Цвет для отображения в расписании (HEX, например "#FF5733")
    /// </summary>
    public string? Color { get; set; }
    
    /// <summary>
    /// Тип услуги: медицинская или социальная
    /// </summary>
    public ServiceType ServiceType { get; set; } = ServiceType.Medical;
    
    /// <summary>
    /// Является ли услуга платной
    /// </summary>
    public bool IsPaid { get; set; } = false;
    
    /// <summary>
    /// Активна ли услуга
    /// </summary>
    public bool IsActive { get; set; } = true;
    
    // Навигационные свойства
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    
    // Many-to-Many связи
    public ICollection<ServiceStaff> ServiceStaffs { get; set; } = new List<ServiceStaff>();
    public ICollection<ServiceRoom> ServiceRooms { get; set; } = new List<ServiceRoom>();
    public ICollection<ServiceEquipment> ServiceEquipments { get; set; } = new List<ServiceEquipment>();
}


