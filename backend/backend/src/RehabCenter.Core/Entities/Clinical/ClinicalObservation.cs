using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Клиническое наблюдение (Аналог FHIR Observation)
/// V4.0: Structured Data Capture для витальных показателей, лабораторных данных, осмотров, шкал
/// </summary>
public class ClinicalObservation : BaseEntity
{
    [Required]
    public Guid EncounterId { get; set; }
    public Encounter Encounter { get; set; } = null!;

    /// <summary>
    /// Категория наблюдения (Vitals, Lab, Exam, Scale)
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Код наблюдения (LOINC или внутренний код, напр. "BodyTemp", "BloodPressure", "HeartRate")
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Название наблюдения (человекочитаемое)
    /// </summary>
    [MaxLength(200)]
    public string? DisplayName { get; set; }

    /// <summary>
    /// Значение наблюдения (JSON: {"value": 36.6, "unit": "C"} или {"systolic": 120, "diastolic": 80, "unit": "mmHg"})
    /// </summary>
    [Required]
    [Column(TypeName = "jsonb")]
    public string Value { get; set; } = "{}";

    /// <summary>
    /// Дата и время наблюдения
    /// </summary>
    [Required]
    public DateTime EffectiveDateTime { get; set; }

    /// <summary>
    /// Кто выполнил наблюдение (Staff)
    /// </summary>
    [Required]
    public Guid PerformerId { get; set; }
    public Staff Staff { get; set; } = null!;

    /// <summary>
    /// Статус наблюдения (preliminary, final, corrected, cancelled)
    /// </summary>
    [MaxLength(50)]
    public string Status { get; set; } = "final";

    /// <summary>
    /// Интерпретация (normal, high, low, critical)
    /// </summary>
    [MaxLength(50)]
    public string? Interpretation { get; set; }

    /// <summary>
    /// Референсные значения (JSON: {"min": 36.0, "max": 37.5, "unit": "C"})
    /// </summary>
    [Column(TypeName = "jsonb")]
    public string? ReferenceRange { get; set; }

    /// <summary>
    /// Дополнительные метаданные (JSON)
    /// </summary>
    [Column(TypeName = "jsonb")]
    public string? Metadata { get; set; }
}







