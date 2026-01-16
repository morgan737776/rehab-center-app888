namespace RehabCenter.Core.Entities;

/// <summary>
/// Отсутствие персонала (отпуск, больничный)
/// </summary>
public class StaffAbsence : BaseEntity
{
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string AbsenceType { get; set; } = string.Empty; // Vacation, SickLeave, etc.
    public string? Reason { get; set; }
    public bool IsApproved { get; set; } = false;
}


