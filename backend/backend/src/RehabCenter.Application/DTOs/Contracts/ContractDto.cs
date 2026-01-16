using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Contracts;

/// <summary>
/// DTO для отображения договора
/// </summary>
public class ContractDto
{
    public Guid Id { get; set; }
    public ContractType Type { get; set; }
    public int? Number { get; set; }
    public ReferralSource ReferralSource { get; set; }
    public Guid? PatientId { get; set; }
    public string? PatientName { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string ContractNumber { get; set; } = string.Empty;
    public DateTime ContractDate { get; set; }
    public CourseType CourseType { get; set; }
    public Gender Gender { get; set; }
    public DateTime DateOfBirth { get; set; }
    public int? Age { get; set; }
    public string? Address { get; set; }
    public string? PrimaryPhone { get; set; }
    public string? SecondaryPhone { get; set; }
    public string? District { get; set; }
    public string? Okrug { get; set; }
    public string? LegalCapacity { get; set; }
    public DisabilityGroup? DisabilityGroup { get; set; }
    public string? MainDiagnosis { get; set; }
    public string? ConcomitantDiseases { get; set; }
    public string? CRI { get; set; }
    public DateTime? DisabilityValidityPeriod { get; set; }
    public string? SNILS { get; set; }
    public string? MobilityRestriction { get; set; }
    public MobilityMethod MobilityMethod { get; set; }
    public string? ClinicAddress { get; set; }
    public DateTime? ServiceActDate { get; set; }
    public string? ClosingMonth { get; set; }
    
    // Процедуры
    public int Physiotherapy { get; set; }
    public int LaserTherapy { get; set; }
    public int Magnetotherapy { get; set; }
    public int LightTherapy { get; set; }
    public int Electrotherapy { get; set; }
    public int Darsonvalization { get; set; }
    public int Phonophoresis { get; set; }
    public int Mechanotherapy { get; set; }
    public int Kinesiotaping { get; set; }
    public int BiofeedbackTherapy { get; set; }
    public int TherapeuticExercise { get; set; }
    public int TherapeuticMassage { get; set; }
    public int ManualMassage { get; set; }
    public int ApparatusLymphaticDrainageMassage { get; set; }
    public int LogopedicAssistanceTotal { get; set; }
    public int LogopedicExamination { get; set; }
    public int LogopedicSession { get; set; }
    public int LogopedicMassage { get; set; }
    public int Observation { get; set; }
    public int HealthStatusAssessment { get; set; }
    public int DisabilityCapabilitiesDiagnosis { get; set; }
    public int ECG { get; set; }
    public int SelfCareSkillsRestoration { get; set; }
    public int SocioEnvironmentalCounseling { get; set; }
    public int PedagogicalEducation { get; set; }
    public int PsychologicalCounseling { get; set; }
    public int PsychologicalDiagnostics { get; set; }
    public int PsychologicalCorrection { get; set; }
    
    // Итоги
    public int TotalCourses { get; set; }
    
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

