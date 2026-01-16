namespace RehabCenter.Core.Entities;

/// <summary>
/// Запрос в очередь на койко-место
/// </summary>
public class BedQueueRequest : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    public int Priority { get; set; } = 5; // 1-10, где 10 - самый высокий приоритет
    public DateTime RequestedDate { get; set; } = DateTime.UtcNow;
    public Guid? RequestedWardId { get; set; }
    public Ward? RequestedWard { get; set; }
    
    public DateTime? AssignedDate { get; set; }
    public Guid? AssignedBedId { get; set; }
    public Bed? AssignedBed { get; set; }
    
    public string? Notes { get; set; }
    public string? Status { get; set; } = "Pending"; // Pending, Assigned, Cancelled
}

