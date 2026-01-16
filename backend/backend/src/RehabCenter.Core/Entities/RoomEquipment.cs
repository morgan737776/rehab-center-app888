namespace RehabCenter.Core.Entities;

/// <summary>
/// Связь кабинета с оборудованием (many-to-many)
/// </summary>
public class RoomEquipment : BaseEntity
{
    public Guid RoomId { get; set; }
    public Room Room { get; set; } = null!;
    
    public Guid EquipmentId { get; set; }
    public Equipment Equipment { get; set; } = null!;
    
    /// <summary>
    /// Постоянное оборудование в кабинете
    /// </summary>
    public bool IsPermanent { get; set; } = false;
    
    public DateTime InstalledDate { get; set; } = DateTime.UtcNow;
    public DateTime? RemovedDate { get; set; }
    
    public string? Notes { get; set; }
}

