namespace RehabCenter.Core.Entities;

/// <summary>
/// Связь сотрудника с оборудованием (назначение оборудования сотруднику)
/// </summary>
public class StaffEquipment : BaseEntity
{
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    public Guid EquipmentId { get; set; }
    public Equipment Equipment { get; set; } = null!;
    
    /// <summary>
    /// Ответственный за оборудование
    /// </summary>
    public bool IsResponsible { get; set; } = false;
    
    public DateTime AssignedDate { get; set; } = DateTime.UtcNow;
    public DateTime? UnassignedDate { get; set; }
    
    public string? Notes { get; set; }
}

