using RehabCenter.Core.Entities;

namespace RehabCenter.Application.DTOs.Equipment;

/// <summary>
/// DTO для оборудования
/// </summary>
public class EquipmentDto
{
    public Guid Id { get; set; }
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
    public Guid? RoomId { get; set; }
    public string? RoomName { get; set; }
    
    // Связанные кабинеты
    public List<EquipmentRoomDto> Rooms { get; set; } = new();
    
    // Связанные сотрудники
    public List<EquipmentStaffDto> Staff { get; set; } = new();
}

/// <summary>
/// DTO для создания оборудования
/// </summary>
public class CreateEquipmentDto
{
    public string Name { get; set; } = string.Empty;
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public string? Manufacturer { get; set; }
    public string? Description { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public DateTime? NextMaintenanceDate { get; set; }
    public DateTime? WarrantyExpiryDate { get; set; }
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Available;
    public string? Location { get; set; }
    public Guid? RoomId { get; set; } // Текущее расположение
    public List<Guid>? RoomIds { get; set; } // Кабинеты, где установлено оборудование
    public List<Guid>? StaffIds { get; set; } // Сотрудники, ответственные за оборудование
}

/// <summary>
/// DTO для обновления оборудования
/// </summary>
public class UpdateEquipmentDto
{
    public string Name { get; set; } = string.Empty;
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public string? Manufacturer { get; set; }
    public string? Description { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public DateTime? NextMaintenanceDate { get; set; }
    public DateTime? WarrantyExpiryDate { get; set; }
    public EquipmentStatus Status { get; set; } = EquipmentStatus.Available;
    public bool IsActive { get; set; } = true;
    public string? Location { get; set; }
    public Guid? RoomId { get; set; }
}

/// <summary>
/// DTO для кабинета с оборудованием
/// </summary>
public class EquipmentRoomDto
{
    public Guid RoomId { get; set; }
    public string RoomName { get; set; } = string.Empty;
    public string? RoomNumber { get; set; }
    public bool IsPermanent { get; set; }
    public DateTime InstalledDate { get; set; }
}

/// <summary>
/// DTO для сотрудника с оборудованием
/// </summary>
public class EquipmentStaffDto
{
    public Guid StaffId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public string? Position { get; set; }
    public bool IsResponsible { get; set; }
    public DateTime AssignedDate { get; set; }
}

