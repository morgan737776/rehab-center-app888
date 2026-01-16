using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Patients;

public class PatientEventDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public EventType EventType { get; set; }
    public DateTime EventDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? Consequences { get; set; }
    public string? ActionsTaken { get; set; }
    public Guid? ReportedByStaffId { get; set; }
    public string? ReportedByStaffName { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreatePatientEventDto
{
    public Guid PatientId { get; set; }
    public EventType EventType { get; set; }
    public DateTime EventDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? Consequences { get; set; }
    public string? ActionsTaken { get; set; }
    public string? Notes { get; set; }
}

public class UpdatePatientEventDto
{
    public EventType EventType { get; set; }
    public DateTime EventDate { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? Consequences { get; set; }
    public string? ActionsTaken { get; set; }
    public string? Notes { get; set; }
}



