namespace RehabCenter.Core.Entities;

/// <summary>
/// Связь сотрудника с кабинетом (many-to-many)
/// </summary>
public class StaffRoom : BaseEntity
{
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    public Guid RoomId { get; set; }
    public Room Room { get; set; } = null!;
    
    /// <summary>
    /// Основной кабинет сотрудника
    /// </summary>
    public bool IsPrimary { get; set; } = false;
    
    public DateTime AssignedDate { get; set; } = DateTime.UtcNow;
    public DateTime? UnassignedDate { get; set; }
    
    public string? Notes { get; set; }
}

