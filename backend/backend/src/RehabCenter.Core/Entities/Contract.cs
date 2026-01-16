using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Договор на оказание реабилитационных услуг
/// </summary>
public class Contract : BaseEntity
{
    // Основная информация
    public ContractType Type { get; set; } // Нестационар дети, Нестационар взрослые, Мобильная форма, Стационар
    public int? Number { get; set; } // Порядковый номер
    public ReferralSource ReferralSource { get; set; } // Кем направлен (МГЦР, КЦМР, ЛЗ, По квоте)
    
    // Информация о пациенте
    public Guid? PatientId { get; set; } // Связь с пациентом (опционально)
    public Patient? Patient { get; set; }
    public string FullName { get; set; } = string.Empty; // ФИО
    public string ContractNumber { get; set; } = string.Empty; // № договора
    public DateTime ContractDate { get; set; } // Дата договора
    public CourseType CourseType { get; set; } // Первичный/Повторный
    public Gender Gender { get; set; } // Пол
    public DateTime DateOfBirth { get; set; } // Дата рождения
    public int? Age { get; set; } // Возраст (вычисляется или вводится)
    public string? Address { get; set; } // Адрес проживания
    public string? PrimaryPhone { get; set; } // Телефон основной
    public string? SecondaryPhone { get; set; } // Телефон дополнительный
    public string? District { get; set; } // Район
    public string? Okrug { get; set; } // Округ
    public string? LegalCapacity { get; set; } // Дееспособность
    public DisabilityGroup? DisabilityGroup { get; set; } // Группа инвалидности (1, 2, 3, нет, РИ)
    public string? MainDiagnosis { get; set; } // Основной диагноз
    public string? ConcomitantDiseases { get; set; } // Сопутствующие заболевания
    public string? CRI { get; set; } // ЦРИ
    public DateTime? DisabilityValidityPeriod { get; set; } // Срок действия инвалидности
    public string? SNILS { get; set; } // СНИЛС
    public string? MobilityRestriction { get; set; } // Степень ограничения в передвижении (ИПРА)
    public MobilityMethod MobilityMethod { get; set; } // Передвигается (самостоятельно, кресло-коляска, ходунки, трость)
    public string? ClinicAddress { get; set; } // Адрес и номер поликлиники, прикрепления (с указанием филиала)
    public DateTime? ServiceActDate { get; set; } // Дата акта оказанных услуг
    public string? ClosingMonth { get; set; } // Месяц закрытия
    
    // Процедуры (количественные показатели)
    public int Physiotherapy { get; set; } = 0;
    public int LaserTherapy { get; set; } = 0;
    public int Magnetotherapy { get; set; } = 0;
    public int LightTherapy { get; set; } = 0;
    public int Electrotherapy { get; set; } = 0;
    public int Darsonvalization { get; set; } = 0;
    public int Phonophoresis { get; set; } = 0;
    public int Mechanotherapy { get; set; } = 0;
    public int Kinesiotaping { get; set; } = 0;
    public int BiofeedbackTherapy { get; set; } = 0;
    public int TherapeuticExercise { get; set; } = 0;
    public int TherapeuticMassage { get; set; } = 0;
    public int ManualMassage { get; set; } = 0;
    public int ApparatusLymphaticDrainageMassage { get; set; } = 0;
    public int LogopedicAssistanceTotal { get; set; } = 0;
    public int LogopedicExamination { get; set; } = 0;
    public int LogopedicSession { get; set; } = 0;
    public int LogopedicMassage { get; set; } = 0;
    public int Observation { get; set; } = 0;
    public int HealthStatusAssessment { get; set; } = 0;
    public int DisabilityCapabilitiesDiagnosis { get; set; } = 0;
    public int ECG { get; set; } = 0;
    public int SelfCareSkillsRestoration { get; set; } = 0;
    public int SocioEnvironmentalCounseling { get; set; } = 0;
    public int PedagogicalEducation { get; set; } = 0;
    public int PsychologicalCounseling { get; set; } = 0;
    public int PsychologicalDiagnostics { get; set; } = 0;
    public int PsychologicalCorrection { get; set; } = 0;
    
    // Итоги
    // ИТОГО КУРСОВ - заполняется только вручную сотрудником, не рассчитывается автоматически
    public int TotalCourses { get; set; } = 0; // ИТОГО (количество курсов)
    
    // Optimistic Concurrency: версия строки для предотвращения конфликтов
    // Значение генерируется в коде перед сохранением
    public byte[] RowVersion { get; set; } = new byte[8];
}

