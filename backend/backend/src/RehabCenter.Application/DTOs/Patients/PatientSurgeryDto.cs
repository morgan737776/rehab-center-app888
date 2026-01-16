namespace RehabCenter.Application.DTOs.Patients;

public class PatientSurgeryDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public DateTime SurgeryDate { get; set; }
    public string SurgeryType { get; set; } = string.Empty;
    public string MedicalInstitution { get; set; } = string.Empty;
    public string? Surgeon { get; set; }
    public string Indication { get; set; } = string.Empty;
    public string? Outcome { get; set; }
    public string? Complications { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreatePatientSurgeryDto
{
    public Guid PatientId { get; set; }
    public DateTime SurgeryDate { get; set; }
    public string SurgeryType { get; set; } = string.Empty;
    public string MedicalInstitution { get; set; } = string.Empty;
    public string? Surgeon { get; set; }
    public string Indication { get; set; } = string.Empty;
    public string? Outcome { get; set; }
    public string? Complications { get; set; }
    public string? Notes { get; set; }
}

public class UpdatePatientSurgeryDto
{
    public DateTime SurgeryDate { get; set; }
    public string SurgeryType { get; set; } = string.Empty;
    public string MedicalInstitution { get; set; } = string.Empty;
    public string? Surgeon { get; set; }
    public string Indication { get; set; } = string.Empty;
    public string? Outcome { get; set; }
    public string? Complications { get; set; }
    public string? Notes { get; set; }
}



