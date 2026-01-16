namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для получения последних значений из предыдущего осмотра
/// Используется для копирования данных в новый документ
/// </summary>
public class LastDocumentValuesDto
{
    /// <summary>
    /// ID последнего документа
    /// </summary>
    public Guid? LastDocumentId { get; set; }

    /// <summary>
    /// Дата последнего осмотра
    /// </summary>
    public DateTime? LastExaminationDate { get; set; }

    /// <summary>
    /// StructuredData из последнего документа (JSON)
    /// </summary>
    public string? StructuredData { get; set; }

    /// <summary>
    /// TextContent из последнего документа
    /// </summary>
    public string? TextContent { get; set; }

    /// <summary>
    /// Витальные показатели из последнего документа
    /// </summary>
    public LastVitalsDto? Vitals { get; set; }

    /// <summary>
    /// Основной диагноз из последнего документа
    /// </summary>
    public string? PrimaryDiagnosisICD10 { get; set; }

    /// <summary>
    /// Описание диагноза из последнего документа
    /// </summary>
    public string? PrimaryDiagnosisDescription { get; set; }
}

/// <summary>
/// Витальные показатели из последнего документа
/// </summary>
public class LastVitalsDto
{
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public int? HeartRate { get; set; }
    public decimal? Temperature { get; set; }
    public int? RespiratoryRate { get; set; }
    public int? SpO2 { get; set; }
}

