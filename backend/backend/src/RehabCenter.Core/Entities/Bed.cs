using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Койка в отделении
/// </summary>
public class Bed : BaseEntity
{
    public Guid WardId { get; set; }
    public Ward Ward { get; set; } = null!;
    
    public string BedNumber { get; set; } = string.Empty;
    public BedStatus Status { get; set; }
    public string? Notes { get; set; }
    
    // Навигационные свойства
    public ICollection<BedOccupancy> Occupancies { get; set; } = new List<BedOccupancy>();
    public ICollection<BedsideProcedure> BedsideProcedures { get; set; } = new List<BedsideProcedure>();
}


