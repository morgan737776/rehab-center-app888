namespace RehabCenter.Core.Entities;

/// <summary>
/// Отделение/Палата
/// </summary>
public class Ward : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int Capacity { get; set; }
    public string? Floor { get; set; }
    public string? Building { get; set; }
    public bool IsActive { get; set; } = true;
    
    // Навигационные свойства
    public ICollection<Bed> Beds { get; set; } = new List<Bed>();
}


