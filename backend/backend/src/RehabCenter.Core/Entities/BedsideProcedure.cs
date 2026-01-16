namespace RehabCenter.Core.Entities;

/// <summary>
/// Процедура у постели пациента
/// </summary>
public class BedsideProcedure : BaseEntity
{
    public Guid BedOccupancyId { get; set; }
    public BedOccupancy BedOccupancy { get; set; } = null!;
    
    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;
    
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    public DateTime PerformedAt { get; set; }
    public string? Notes { get; set; }
    public string? Result { get; set; }
}


