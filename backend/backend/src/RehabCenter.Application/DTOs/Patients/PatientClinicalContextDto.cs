namespace RehabCenter.Application.DTOs.Patients;

/// <summary>
/// Клинический контекст пациента для отображения в "шапке" медицинского интерфейса
/// Содержит критически важную информацию, которую врач должен видеть сразу
/// </summary>
public class PatientClinicalContextDto
{
    /// <summary>
    /// Основная информация о пациенте
    /// </summary>
    public PatientBasicInfoDto BasicInfo { get; set; } = new();

    /// <summary>
    /// Аллергии и непереносимости (критично для безопасности)
    /// </summary>
    public PatientAllergiesDto Allergies { get; set; } = new();

    /// <summary>
    /// Хронические заболевания
    /// </summary>
    public List<ChronicDiseaseDto> ChronicDiseases { get; set; } = new();

    /// <summary>
    /// Текущие активные медикаменты
    /// </summary>
    public List<ActiveMedicationDto> ActiveMedications { get; set; } = new();

    /// <summary>
    /// Последние витальные показатели (за последние 24 часа)
    /// </summary>
    public LatestVitalsDto? LatestVitals { get; set; }

    /// <summary>
    /// Последние результаты лабораторных исследований (за последние 7 дней)
    /// </summary>
    public List<LabResultDto> RecentLabResults { get; set; } = new();

    /// <summary>
    /// Активные назначения (не выполненные)
    /// </summary>
    public List<ActiveOrderDto> ActiveOrders { get; set; } = new();

    /// <summary>
    /// Последний диагноз (основной)
    /// </summary>
    public string? LastPrimaryDiagnosis { get; set; }

    /// <summary>
    /// Последний диагноз (МКБ-10)
    /// </summary>
    public string? LastPrimaryDiagnosisICD10 { get; set; }

    /// <summary>
    /// Критические предупреждения (например, "Аллергия на пенициллин", "Требуется МНО")
    /// </summary>
    public List<string> CriticalWarnings { get; set; } = new();
}

/// <summary>
/// Базовая информация о пациенте
/// </summary>
public class PatientBasicInfoDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int Age { get; set; }
    public string? BloodType { get; set; }
    public string? Gender { get; set; }
    public DateTime DateOfBirth { get; set; }
}

/// <summary>
/// Аллергии и непереносимости
/// </summary>
public class PatientAllergiesDto
{
    /// <summary>
    /// Общий список аллергий (текст)
    /// </summary>
    public string? Allergies { get; set; }

    /// <summary>
    /// Детальный список аллергий
    /// </summary>
    public string? AllergiesDetailed { get; set; }

    /// <summary>
    /// Пищевые аллергии
    /// </summary>
    public string? FoodAllergies { get; set; }

    /// <summary>
    /// Аллергии на материалы
    /// </summary>
    public string? MaterialAllergies { get; set; }

    /// <summary>
    /// Непереносимость препаратов
    /// </summary>
    public string? DrugIntolerances { get; set; }

    /// <summary>
    /// Противопоказания
    /// </summary>
    public string? Contraindications { get; set; }

    /// <summary>
    /// Есть ли критические аллергии (для предупреждения)
    /// </summary>
    public bool HasCriticalAllergies => !string.IsNullOrWhiteSpace(Allergies) ||
                                        !string.IsNullOrWhiteSpace(DrugIntolerances) ||
                                        !string.IsNullOrWhiteSpace(Contraindications);
}

/// <summary>
/// Хроническое заболевание
/// </summary>
public class ChronicDiseaseDto
{
    public string ICD10Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime? DiagnosedDate { get; set; }
}

/// <summary>
/// Активное медикаментозное назначение
/// </summary>
public class ActiveMedicationDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Route { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? PrescribedBy { get; set; }
}

/// <summary>
/// Последние витальные показатели
/// </summary>
public class LatestVitalsDto
{
    public DateTime? RecordedAt { get; set; }
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public int? HeartRate { get; set; }
    public decimal? Temperature { get; set; }
    public int? RespiratoryRate { get; set; }
    public int? SpO2 { get; set; }
    public double? Weight { get; set; }
}

/// <summary>
/// Результат лабораторного исследования
/// </summary>
public class LabResultDto
{
    public Guid Id { get; set; }
    public string TestName { get; set; } = string.Empty;
    public string? TestCode { get; set; }
    public string? Value { get; set; }
    public string? Unit { get; set; }
    public string? ReferenceRange { get; set; }
    public string? Interpretation { get; set; }
    public DateTime EffectiveDateTime { get; set; }
    public bool IsAbnormal { get; set; }
}

/// <summary>
/// Активное назначение
/// </summary>
public class ActiveOrderDto
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Instructions { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string Priority { get; set; } = string.Empty;
    public int PendingExecutions { get; set; }
}

