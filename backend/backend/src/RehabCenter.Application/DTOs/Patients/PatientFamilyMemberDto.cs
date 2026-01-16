using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Patients;

public class PatientFamilyMemberDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Relation { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public ContactPriority Priority { get; set; }
    public string? HealthStatus { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreatePatientFamilyMemberDto
{
    public Guid PatientId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Relation { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public ContactPriority Priority { get; set; } = ContactPriority.Secondary;
    public string? HealthStatus { get; set; }
    public string? Notes { get; set; }
}

public class UpdatePatientFamilyMemberDto
{
    public string FullName { get; set; } = string.Empty;
    public string Relation { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public ContactPriority Priority { get; set; }
    public string? HealthStatus { get; set; }
    public string? Notes { get; set; }
}



