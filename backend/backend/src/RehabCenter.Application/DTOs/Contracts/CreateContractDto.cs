using RehabCenter.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Contracts;

/// <summary>
/// DTO для создания договора
/// </summary>
public class CreateContractDto
{
    [Required]
    public ContractType Type { get; set; }
    
    public int? Number { get; set; }
    
    [Required]
    public ReferralSource ReferralSource { get; set; }
    
    public Guid? PatientId { get; set; }
    
    [Required(ErrorMessage = "ФИО обязательно для заполнения")]
    [StringLength(500)]
    public string FullName { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Номер договора обязателен для заполнения")]
    [StringLength(100)]
    public string ContractNumber { get; set; } = string.Empty;
    
    [Required]
    public DateTime ContractDate { get; set; }
    
    [Required]
    public CourseType CourseType { get; set; }
    
    [Required]
    public Gender Gender { get; set; }
    
    [Required]
    public DateTime DateOfBirth { get; set; }
    
    [Range(0, 150, ErrorMessage = "Возраст должен быть от 0 до 150")]
    public int? Age { get; set; }
    
    [StringLength(500)]
    public string? Address { get; set; }
    
    [StringLength(50)]
    public string? PrimaryPhone { get; set; }
    
    [StringLength(50)]
    public string? SecondaryPhone { get; set; }
    
    [StringLength(100)]
    public string? District { get; set; }
    
    [StringLength(100)]
    public string? Okrug { get; set; }
    
    [StringLength(200)]
    public string? LegalCapacity { get; set; }
    
    public DisabilityGroup? DisabilityGroup { get; set; }
    
    [StringLength(500)]
    public string? MainDiagnosis { get; set; }
    
    [StringLength(1000)]
    public string? ConcomitantDiseases { get; set; }
    
    [StringLength(100)]
    public string? CRI { get; set; }
    
    public DateTime? DisabilityValidityPeriod { get; set; }
    
    [StringLength(20)]
    public string? SNILS { get; set; }
    
    [StringLength(200)]
    public string? MobilityRestriction { get; set; }
    
    [Required]
    public MobilityMethod MobilityMethod { get; set; }
    
    [StringLength(500)]
    public string? ClinicAddress { get; set; }
    
    public DateTime? ServiceActDate { get; set; }
    
    [StringLength(50)]
    public string? ClosingMonth { get; set; }
    
    // Процедуры (количественные показатели)
    [Range(0, 9999, ErrorMessage = "Количество процедур должно быть от 0 до 9999")]
    public int Physiotherapy { get; set; } = 0;
    
    [Range(0, 9999)]
    public int LaserTherapy { get; set; } = 0;
    
    [Range(0, 9999)]
    public int Magnetotherapy { get; set; } = 0;
    
    [Range(0, 9999)]
    public int LightTherapy { get; set; } = 0;
    
    [Range(0, 9999)]
    public int Electrotherapy { get; set; } = 0;
    
    [Range(0, 9999)]
    public int Darsonvalization { get; set; } = 0;
    
    [Range(0, 9999)]
    public int Phonophoresis { get; set; } = 0;
    
    [Range(0, 9999)]
    public int Mechanotherapy { get; set; } = 0;
    
    [Range(0, 9999)]
    public int Kinesiotaping { get; set; } = 0;
    
    [Range(0, 9999)]
    public int BiofeedbackTherapy { get; set; } = 0;
    
    [Range(0, 9999)]
    public int TherapeuticExercise { get; set; } = 0;
    
    [Range(0, 9999)]
    public int TherapeuticMassage { get; set; } = 0;
    
    [Range(0, 9999)]
    public int ManualMassage { get; set; } = 0;
    
    [Range(0, 9999)]
    public int ApparatusLymphaticDrainageMassage { get; set; } = 0;
    
    [Range(0, 9999)]
    public int LogopedicAssistanceTotal { get; set; } = 0;
    
    [Range(0, 9999)]
    public int LogopedicExamination { get; set; } = 0;
    
    [Range(0, 9999)]
    public int LogopedicSession { get; set; } = 0;
    
    [Range(0, 9999)]
    public int LogopedicMassage { get; set; } = 0;
    
    [Range(0, 9999)]
    public int Observation { get; set; } = 0;
    
    [Range(0, 9999)]
    public int HealthStatusAssessment { get; set; } = 0;
    
    [Range(0, 9999)]
    public int DisabilityCapabilitiesDiagnosis { get; set; } = 0;
    
    [Range(0, 9999)]
    public int ECG { get; set; } = 0;
    
    [Range(0, 9999)]
    public int SelfCareSkillsRestoration { get; set; } = 0;
    
    [Range(0, 9999)]
    public int SocioEnvironmentalCounseling { get; set; } = 0;
    
    [Range(0, 9999)]
    public int PedagogicalEducation { get; set; } = 0;
    
    [Range(0, 9999)]
    public int PsychologicalCounseling { get; set; } = 0;
    
    [Range(0, 9999)]
    public int PsychologicalDiagnostics { get; set; } = 0;
    
    [Range(0, 9999)]
    public int PsychologicalCorrection { get; set; } = 0;
    
    // Итоги
    // ИТОГО КУРСОВ - заполняется только вручную сотрудником, не рассчитывается автоматически
    [Range(0, int.MaxValue)]
    public int TotalCourses { get; set; } = 0;
}

