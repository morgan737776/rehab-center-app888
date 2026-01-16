using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

using RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Пациент - Электронная медицинская карта (ЭМК)
/// </summary>
public class Patient : BaseEntity
{
    // Персональные данные
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    
    // Контактная информация
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    
    // Адрес регистрации и фактический адрес
    public string? RegisteredAddress { get; set; }
    public string? ActualAddress { get; set; }
    
    // Координаты адреса (для мобильных бригад)
    public double? AddressLatitude { get; set; }
    public double? AddressLongitude { get; set; }
    
    // Синхронизация с внешней ЭМК
    public string? ExternalEMKId { get; set; } // ID в внешней системе ЭМК
    public DateTime? LastSyncedWithEMK { get; set; } // Последняя синхронизация
    public bool IsEMKSynced { get; set; } // Флаг синхронизации
    
    // MDM: История слияний пациентов
    [System.Text.Json.Serialization.JsonIgnore]
    [Column(TypeName = "jsonb")]
    public string? MergeHistory { get; set; } // JSON: {"mergedFrom": [...], "mergedInto": {...}}
    
    // Паспортные данные
    public string? PassportSeries { get; set; }
    public string? PassportNumber { get; set; }
    public string? PassportIssuedBy { get; set; }
    public DateTime? PassportIssueDate { get; set; }
    public string? PassportSubdivisionCode { get; set; }
    public string? SNILS { get; set; }
    public string? MedicalPolicy { get; set; }
    
    // Инвалидность
    public DisabilityGroup? DisabilityGroup { get; set; }
    
    // Дееспособность и опека
    public LegalCapacityStatus LegalCapacityStatus { get; set; } = LegalCapacityStatus.Capable;
    public string? GuardianFullName { get; set; }
    public string? GuardianRelation { get; set; }
    public string? GuardianPhone { get; set; }
    public string? GuardianPassportSeries { get; set; }
    public string? GuardianPassportNumber { get; set; }
    public string? GuardianDecisionBasis { get; set; }
    public string? GuardianDocumentNumber { get; set; }
    public DateTime? GuardianDocumentDate { get; set; }
    
    // Медицинские данные
    public string? BloodType { get; set; }
    public double? Height { get; set; }
    public double? Weight { get; set; }
    
    // ЭМК данные
    public string? MedicalHistory { get; set; }
    public string? Allergies { get; set; }
    public string? Contraindications { get; set; }
    public string? ChronicDiseases { get; set; }
    public string? CurrentMedications { get; set; }
    
    // Экстренный контакт
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public string? EmergencyContactRelation { get; set; }
    
    // ========== РАСШИРЕННЫЕ ПЕРСОНАЛЬНЫЕ ДАННЫЕ ==========
    
    // Социально-демографические данные
    public SocialStatus? SocialStatus { get; set; }
    public EducationLevel? EducationLevel { get; set; }
    public string? Profession { get; set; } // Профессия/специальность
    public string? Workplace { get; set; } // Место работы/учебы
    public string? WorkPosition { get; set; } // Должность
    public string? WorkAddress { get; set; } // Адрес места работы
    public int? WorkExperienceYears { get; set; } // Трудовой стаж (лет)
    public MaritalStatus? MaritalStatus { get; set; }
    public int? ChildrenCount { get; set; } // Количество детей
    
    // Расширенная контактная информация
    public string? PhoneSecondary { get; set; } // Дополнительный телефон
    public string? PhoneWork { get; set; } // Рабочий телефон
    public string? EmailSecondary { get; set; } // Дополнительный email
    public string? WhatsApp { get; set; } // WhatsApp номер
    public string? Telegram { get; set; } // Telegram username
    public string? Viber { get; set; } // Viber номер
    
    // Жилищные условия
    public HousingType? HousingType { get; set; }
    public int? Floor { get; set; } // Этаж (для квартиры)
    public bool? HasElevator { get; set; } // Наличие лифта
    public double? HousingArea { get; set; } // Площадь жилья (м²)
    public int? ResidentsCount { get; set; } // Количество проживающих
    public string? HousingConditions { get; set; } // Условия проживания (удовлетворительные/неудовлетворительные)
    public bool? IsAccessibleForDisabled { get; set; } // Доступность для инвалидов (пандус, поручни и т.д.)
    public double? DistanceToClinic { get; set; } // Расстояние до поликлиники (км)
    
    // Социально-экономические данные
    public IncomeLevel? IncomeLevel { get; set; }
    public string? IncomeSources { get; set; } // Источники дохода (зарплата, пенсия, пособия)
    public string? SocialBenefits { get; set; } // Социальные льготы (перечень)
    public bool? HasFreeTreatmentRight { get; set; } // Право на бесплатное лечение
    public string? FreeTreatmentBasis { get; set; } // Основание для бесплатного лечения
    public bool? HasPrivateInsurance { get; set; } // Наличие ДМС
    public string? PrivateInsuranceCompany { get; set; } // Компания ДМС
    
    // Расширенные медицинские данные
    public string? AllergiesDetailed { get; set; } // Детальный список аллергий (JSON или текст)
    public string? FoodAllergies { get; set; } // Пищевые аллергии
    public string? MaterialAllergies { get; set; } // Аллергии на материалы (латекс, металлы)
    public string? DrugIntolerances { get; set; } // Непереносимость препаратов
    public string? FamilyMedicalHistory { get; set; } // Наследственные заболевания в семье
    public string? GeneticRisks { get; set; } // Генетические риски
    
    // Функциональные ограничения (детальные)
    public string? MobilityLimitations { get; set; } // Ограничения передвижения
    public string? SelfCareLimitations { get; set; } // Ограничения самообслуживания
    public string? CommunicationLimitations { get; set; } // Ограничения общения
    public string? CognitiveLimitations { get; set; } // Когнитивные нарушения
    public string? PsychologicalState { get; set; } // Психоэмоциональное состояние
    
    // Навигационные свойства
    public ICollection<Diagnosis> Diagnoses { get; set; } = new List<Diagnosis>();
    public ICollection<RehabilitationCourse> RehabilitationCourses { get; set; } = new List<RehabilitationCourse>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
    public ICollection<ProgressMetric> ProgressMetrics { get; set; } = new List<ProgressMetric>();
    public ICollection<Document> Documents { get; set; } = new List<Document>();
    public ICollection<BedOccupancy> BedOccupancies { get; set; } = new List<BedOccupancy>();
    public ICollection<Clinical.Medication> Medications { get; set; } = new List<Clinical.Medication>();
    public ICollection<MedicalHistoryEntry> MedicalHistoryEntries { get; set; } = new List<MedicalHistoryEntry>();
    
    // Клинические сущности (ЕМИАС)
    public ICollection<Clinical.Encounter> Encounters { get; set; } = new List<Clinical.Encounter>();
    
    // Расширенные данные (новые связанные сущности)
    public ICollection<PatientFamilyMember> FamilyMembers { get; set; } = new List<PatientFamilyMember>();
    public ICollection<PatientHospitalization> Hospitalizations { get; set; } = new List<PatientHospitalization>();
    public ICollection<PatientSurgery> Surgeries { get; set; } = new List<PatientSurgery>();
    public ICollection<PatientTSR> TechnicalRehabilitationAids { get; set; } = new List<PatientTSR>();
    public ICollection<PatientEvent> Events { get; set; } = new List<PatientEvent>();
    
    // Вычисляемое свойство
    public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
    
    // Вычисляемое свойство для возраста
    public int Age => DateTime.Today.Year - DateOfBirth.Year - (DateTime.Today.DayOfYear < DateOfBirth.DayOfYear ? 1 : 0);
    
    // Optimistic Concurrency: версия строки для предотвращения конфликтов
    // УБРАН [Timestamp] - используем конфигурацию EF Core для управления этим полем
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
