using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Кабинет/Помещение для процедур (отдельно от палат для стационара)
/// </summary>
public class Room : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Number { get; set; } // Номер кабинета
    public string? Description { get; set; }
    
    // Расположение
    public string? Floor { get; set; }
    public string? Building { get; set; }
    public string? Location { get; set; }
    
    // Характеристики
    public int Capacity { get; set; } = 1; // Вместимость (количество пациентов одновременно)
    public decimal? Area { get; set; } // Площадь в м²
    
    // Оборудование в кабинете (JSON массив ID оборудования)
    public string? EquipmentIdsJson { get; set; }
    
    // Доступность
    public bool IsActive { get; set; } = true;
    public ResourceAvailabilityStatus AvailabilityStatus { get; set; } = ResourceAvailabilityStatus.Available;
    
    // График работы кабинета (JSON)
    public string? WorkScheduleJson { get; set; }
    
    // Связь с ресурсами (для обратной совместимости)
    public Guid? ResourceId { get; set; }
    public Resource? Resource { get; set; }
    
    // Основной сотрудник кабинета
    public Guid? PrimaryStaffId { get; set; }
    public Staff? PrimaryStaff { get; set; }
    
    // Навигационные свойства
    public ICollection<StaffRoom> StaffRooms { get; set; } = new List<StaffRoom>();
    public ICollection<RoomEquipment> RoomEquipments { get; set; } = new List<RoomEquipment>();
    public ICollection<Equipment> Equipments { get; set; } = new List<Equipment>(); // Оборудование, расположенное в кабинете
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    
    // Связи с услугами
    public ICollection<ServiceRoom> ServiceRooms { get; set; } = new List<ServiceRoom>();
}


