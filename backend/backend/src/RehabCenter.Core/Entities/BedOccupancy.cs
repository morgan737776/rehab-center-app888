namespace RehabCenter.Core.Entities;

/// <summary>
/// Размещение пациента на койке
/// </summary>
public class BedOccupancy : BaseEntity
{
    public Guid BedId { get; set; }
    public Bed Bed { get; set; } = null!;
    
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    public DateTime AdmissionDate { get; set; }
    public DateTime? DischargeDate { get; set; }
    public DateTime? PlannedDischargeDate { get; set; }
    
    public string? AdmissionReason { get; set; }
    public string? DischargeReason { get; set; }
    
    // Bedside процедуры
    public ICollection<BedsideProcedure> BedsideProcedures { get; set; } = new List<BedsideProcedure>();

    public string? Notes { get; set; }
}


