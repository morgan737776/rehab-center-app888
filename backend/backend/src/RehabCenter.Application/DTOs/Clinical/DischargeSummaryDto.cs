namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для выписного эпикриза
/// V4.0: Auto-Summary - автоматически генерируемый документ
/// </summary>
public class DischargeSummaryDto
{
    /// <summary>
    /// HTML/Markdown содержимое для редактора
    /// </summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>
    /// Структурированные данные для дальнейшей обработки
    /// </summary>
    public DischargeSummaryDataDto Data { get; set; } = new();
}

/// <summary>
/// Структурированные данные выписного эпикриза
/// </summary>
public class DischargeSummaryDataDto
{
    public PatientInfoDto? PatientInfo { get; set; }
    public EncounterDatesDto? EncounterDates { get; set; }
    public List<DiagnosisDto> Diagnoses { get; set; } = new();
    public List<MedicationSummaryDto> Medications { get; set; } = new();
    public List<ProcedureSummaryDto> Procedures { get; set; } = new();
    public ScaleComparisonDto? ScaleComparison { get; set; }
    public List<string> Recommendations { get; set; } = new();
}

/// <summary>
/// Информация о пациенте
/// </summary>
public class PatientInfoDto
{
    public string FullName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? SNILS { get; set; }
}

/// <summary>
/// Даты Encounter
/// </summary>
public class EncounterDatesDto
{
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public int? DurationDays { get; set; }
}

/// <summary>
/// Сводка по лекарствам
/// </summary>
public class MedicationSummaryDto
{
    public string DrugName { get; set; } = string.Empty;
    public string? Dose { get; set; }
    public string? Frequency { get; set; }
    public string? Route { get; set; }
    public string? Duration { get; set; }
    public string? Instructions { get; set; }
}

/// <summary>
/// Сводка по процедурам
/// </summary>
public class ProcedureSummaryDto
{
    public string ServiceName { get; set; } = string.Empty;
    public int? SessionsCount { get; set; }
    public string? Frequency { get; set; }
}

/// <summary>
/// Сравнение шкал (входящий vs исходящий)
/// </summary>
public class ScaleComparisonDto
{
    public string ScaleType { get; set; } = string.Empty;
    public int? AdmissionScore { get; set; }
    public int? DischargeScore { get; set; }
    public int? ScoreChange { get; set; }
    public string? AdmissionInterpretation { get; set; }
    public string? DischargeInterpretation { get; set; }
}

