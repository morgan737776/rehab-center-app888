namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для SOAP-дневника (Progress Note)
/// V4.0: Smart Templates - структурированный SOAP формат
/// </summary>
public class SoapNoteDto
{
    /// <summary>
    /// Subjective (S) - Субъективные данные
    /// </summary>
    public SoapSubjectiveDto? Subjective { get; set; }

    /// <summary>
    /// Objective (O) - Объективные данные
    /// </summary>
    public SoapObjectiveDto? Objective { get; set; }

    /// <summary>
    /// Assessment (A) - Оценка
    /// </summary>
    public SoapAssessmentDto? Assessment { get; set; }

    /// <summary>
    /// Plan (P) - План
    /// </summary>
    public SoapPlanDto? Plan { get; set; }
}

/// <summary>
/// Subjective часть SOAP
/// </summary>
public class SoapSubjectiveDto
{
    /// <summary>
    /// Жалобы пациента
    /// </summary>
    public string? Complaints { get; set; }

    /// <summary>
    /// Анамнез заболевания (Anamnesis morbi)
    /// </summary>
    public string? HistoryOfPresentIllness { get; set; }

    /// <summary>
    /// Анамнез жизни (Anamnesis vitae)
    /// </summary>
    public string? PastMedicalHistory { get; set; }

    /// <summary>
    /// Аллергии
    /// </summary>
    public List<string>? Allergies { get; set; }

    /// <summary>
    /// Текущие лекарства
    /// </summary>
    public List<string>? CurrentMedications { get; set; }

    /// <summary>
    /// Социальный анамнез
    /// </summary>
    public string? SocialHistory { get; set; }
}

/// <summary>
/// Objective часть SOAP
/// </summary>
public class SoapObjectiveDto
{
    /// <summary>
    /// Витальные показатели
    /// </summary>
    public VitalsDto? VitalSigns { get; set; }

    /// <summary>
    /// Физикальный осмотр
    /// </summary>
    public PhysicalExaminationDto? PhysicalExamination { get; set; }

    /// <summary>
    /// Результаты лабораторных исследований
    /// </summary>
    public List<LabResultDto>? LabResults { get; set; }

    /// <summary>
    /// Результаты инструментальных исследований
    /// </summary>
    public List<ImagingResultDto>? ImagingResults { get; set; }
}

/// <summary>
/// Assessment часть SOAP
/// </summary>
public class SoapAssessmentDto
{
    /// <summary>
    /// Основной диагноз
    /// </summary>
    public DiagnosisDto? PrimaryDiagnosis { get; set; }

    /// <summary>
    /// Сопутствующие диагнозы
    /// </summary>
    public List<DiagnosisDto>? SecondaryDiagnoses { get; set; }

    /// <summary>
    /// Клиническое заключение
    /// </summary>
    public string? ClinicalImpression { get; set; }

    /// <summary>
    /// Оценка динамики
    /// </summary>
    public string? ProgressAssessment { get; set; }
}

/// <summary>
/// Plan часть SOAP
/// </summary>
public class SoapPlanDto
{
    /// <summary>
    /// Лекарственные назначения
    /// </summary>
    public List<MedicationPlanDto>? Medications { get; set; }

    /// <summary>
    /// Процедуры и манипуляции
    /// </summary>
    public List<ProcedurePlanDto>? Procedures { get; set; }

    /// <summary>
    /// Рекомендации
    /// </summary>
    public List<string>? Recommendations { get; set; }

    /// <summary>
    /// Наблюдение
    /// </summary>
    public string? Monitoring { get; set; }

    /// <summary>
    /// Обучение пациента
    /// </summary>
    public string? PatientEducation { get; set; }
}

/// <summary>
/// Физикальный осмотр
/// </summary>
public class PhysicalExaminationDto
{
    public string? GeneralAppearance { get; set; }
    public string? Skin { get; set; }
    public string? Respiratory { get; set; }
    public string? Cardiovascular { get; set; }
    public string? Abdomen { get; set; }
    public string? Neurological { get; set; }
    public string? Musculoskeletal { get; set; }
    public string? Other { get; set; }
}

// DiagnosisDto определен в отдельном файле DiagnosisDto.cs

/// <summary>
/// План лекарственной терапии
/// </summary>
public class MedicationPlanDto
{
    public Guid? DrugId { get; set; }
    public string? DrugName { get; set; }
    public string? Dose { get; set; }
    public string? Frequency { get; set; }
    public string? Route { get; set; }
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
}

/// <summary>
/// План процедур
/// </summary>
public class ProcedurePlanDto
{
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public string? Frequency { get; set; }
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
}

/// <summary>
/// Результат инструментального исследования
/// </summary>
public class ImagingResultDto
{
    public string? Type { get; set; } // "X-Ray", "CT", "MRI", "Ultrasound"
    public string? BodyPart { get; set; }
    public string? Findings { get; set; }
    public string? Impression { get; set; }
    public DateTime? StudyDate { get; set; }
}







