namespace RehabCenter.Application.DTOs.Patients;

public class PatientHospitalizationDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public DateTime AdmissionDate { get; set; }
    public DateTime? DischargeDate { get; set; }
    public string MedicalInstitution { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? AdmissionDiagnosis { get; set; }
    public string? DischargeDiagnosis { get; set; }
    public string? Treatment { get; set; }
    public string? Outcome { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreatePatientHospitalizationDto
{
    public Guid PatientId { get; set; }
    public DateTime AdmissionDate { get; set; }
    public DateTime? DischargeDate { get; set; }
    public string MedicalInstitution { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? AdmissionDiagnosis { get; set; }
    public string? DischargeDiagnosis { get; set; }
    public string? Treatment { get; set; }
    public string? Outcome { get; set; }
    public string? Notes { get; set; }
}

public class UpdatePatientHospitalizationDto
{
    public DateTime AdmissionDate { get; set; }
    public DateTime? DischargeDate { get; set; }
    public string MedicalInstitution { get; set; } = string.Empty;
    public string? Department { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? AdmissionDiagnosis { get; set; }
    public string? DischargeDiagnosis { get; set; }
    public string? Treatment { get; set; }
    public string? Outcome { get; set; }
    public string? Notes { get; set; }
}



