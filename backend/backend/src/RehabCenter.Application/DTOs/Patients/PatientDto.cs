using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Patients;

public class PatientDto
{
    public Guid Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string FullName { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public int Age { get; set; }
    public Gender Gender { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? RegisteredAddress { get; set; }
    public string? ActualAddress { get; set; }
    public string? PassportSeries { get; set; }
    public string? PassportNumber { get; set; }
    public string? PassportIssuedBy { get; set; }
    public DateTime? PassportIssueDate { get; set; }
    public string? PassportSubdivisionCode { get; set; }
    public string? SNILS { get; set; }
    public string? MedicalPolicy { get; set; }
    public DisabilityGroup? DisabilityGroup { get; set; }
    public LegalCapacityStatus LegalCapacityStatus { get; set; }
    public string? GuardianFullName { get; set; }
    public string? GuardianRelation { get; set; }
    public string? GuardianPhone { get; set; }
    public string? GuardianPassportSeries { get; set; }
    public string? GuardianPassportNumber { get; set; }
    public string? GuardianDecisionBasis { get; set; }
    public string? GuardianDocumentNumber { get; set; }
    public DateTime? GuardianDocumentDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public int DiagnosesCount { get; set; }
    public int ActiveCoursesCount { get; set; }
    public string? ExternalEMKId { get; set; }
    public bool IsEMKSynced { get; set; }
    public DateTime? LastSyncedWithEMK { get; set; }
    
    // Расширенные персональные данные
    public SocialStatus? SocialStatus { get; set; }
    public EducationLevel? EducationLevel { get; set; }
    public string? Profession { get; set; }
    public string? Workplace { get; set; }
    public string? WorkPosition { get; set; }
    public string? WorkAddress { get; set; }
    public int? WorkExperienceYears { get; set; }
    public MaritalStatus? MaritalStatus { get; set; }
    public int? ChildrenCount { get; set; }
    
    // Расширенная контактная информация
    public string? PhoneSecondary { get; set; }
    public string? PhoneWork { get; set; }
    public string? EmailSecondary { get; set; }
    public string? WhatsApp { get; set; }
    public string? Telegram { get; set; }
    public string? Viber { get; set; }
    
    // Жилищные условия
    public HousingType? HousingType { get; set; }
    public int? Floor { get; set; }
    public bool? HasElevator { get; set; }
    public double? HousingArea { get; set; }
    public int? ResidentsCount { get; set; }
    public string? HousingConditions { get; set; }
    public bool? IsAccessibleForDisabled { get; set; }
    public double? DistanceToClinic { get; set; }
    
    // Социально-экономические данные
    public IncomeLevel? IncomeLevel { get; set; }
    public string? IncomeSources { get; set; }
    public string? SocialBenefits { get; set; }
    public bool? HasFreeTreatmentRight { get; set; }
    public string? FreeTreatmentBasis { get; set; }
    public bool? HasPrivateInsurance { get; set; }
    public string? PrivateInsuranceCompany { get; set; }
    
    // Расширенные медицинские данные
    public string? AllergiesDetailed { get; set; }
    public string? FoodAllergies { get; set; }
    public string? MaterialAllergies { get; set; }
    public string? DrugIntolerances { get; set; }
    public string? FamilyMedicalHistory { get; set; }
    public string? GeneticRisks { get; set; }
    
    // Функциональные ограничения
    public string? MobilityLimitations { get; set; }
    public string? SelfCareLimitations { get; set; }
    public string? CommunicationLimitations { get; set; }
    public string? CognitiveLimitations { get; set; }
    public string? PsychologicalState { get; set; }
    
    // Медицинские данные (базовые)
    public string? BloodType { get; set; }
    public double? Height { get; set; }
    public double? Weight { get; set; }
    public string? MedicalHistory { get; set; }
    public string? Allergies { get; set; }
    public string? Contraindications { get; set; }
    public string? ChronicDiseases { get; set; }
    public string? CurrentMedications { get; set; }
}

















