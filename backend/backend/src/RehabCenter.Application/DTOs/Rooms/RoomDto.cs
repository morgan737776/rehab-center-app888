using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Rooms;

/// <summary>
/// DTO для кабинета
/// </summary>
public class RoomDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Number { get; set; }
    public string? Description { get; set; }
    
    // Расположение
    public string? Floor { get; set; }
    public string? Building { get; set; }
    public string? Location { get; set; }
    
    // Характеристики
    public int Capacity { get; set; } = 1;
    public decimal? Area { get; set; }
    
    // Доступность
    public bool IsActive { get; set; } = true;
    public ResourceAvailabilityStatus AvailabilityStatus { get; set; } = ResourceAvailabilityStatus.Available;
    
    // Основной сотрудник
    public Guid? PrimaryStaffId { get; set; }
    public string? PrimaryStaffName { get; set; }
    
    // Связанные сотрудники
    public List<RoomStaffDto> Staff { get; set; } = new();
    
    // Оборудование в кабинете
    public List<RoomEquipmentDto> Equipment { get; set; } = new();
    
    // Статистика
    public int TotalAppointments { get; set; }
    public int UpcomingAppointments { get; set; }
}

/// <summary>
/// DTO для создания кабинета
/// </summary>
public class CreateRoomDto
{
    public string Name { get; set; } = string.Empty;
    public string? Number { get; set; }
    public string? Description { get; set; }
    public string? Floor { get; set; }
    public string? Building { get; set; }
    public string? Location { get; set; }
    public int Capacity { get; set; } = 1;
    public decimal? Area { get; set; }
    public Guid? PrimaryStaffId { get; set; }
    public List<Guid>? StaffIds { get; set; } // Список сотрудников для назначения
    public List<Guid>? EquipmentIds { get; set; } // Список оборудования для установки
}

/// <summary>
/// DTO для обновления кабинета
/// </summary>
public class UpdateRoomDto
{
    public string Name { get; set; } = string.Empty;
    public string? Number { get; set; }
    public string? Description { get; set; }
    public string? Floor { get; set; }
    public string? Building { get; set; }
    public string? Location { get; set; }
    public int Capacity { get; set; } = 1;
    public decimal? Area { get; set; }
    public bool IsActive { get; set; } = true;
    public ResourceAvailabilityStatus AvailabilityStatus { get; set; } = ResourceAvailabilityStatus.Available;
    public Guid? PrimaryStaffId { get; set; }
}

/// <summary>
/// DTO для сотрудника кабинета
/// </summary>
public class RoomStaffDto
{
    public Guid StaffId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public string? Position { get; set; }
    public bool IsPrimary { get; set; }
    public DateTime AssignedDate { get; set; }
}

/// <summary>
/// DTO для оборудования в кабинете
/// </summary>
public class RoomEquipmentDto
{
    public Guid EquipmentId { get; set; }
    public string EquipmentName { get; set; } = string.Empty;
    public string? Model { get; set; }
    public bool IsPermanent { get; set; }
    public DateTime InstalledDate { get; set; }
}

