using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Оценка по шкале реабилитации (Barthel, Rankin, Rivermead, и т.д.)
/// V4.0: Structured Data Capture для шкал реабилитации
/// </summary>
public class RehabScaleAssessment : BaseEntity
{
    [Required]
    public Guid EncounterId { get; set; }
    public Encounter Encounter { get; set; } = null!;

    /// <summary>
    /// Тип шкалы (Barthel, Rankin, Rivermead, FIM, и т.д.)
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ScaleType { get; set; } = string.Empty;

    /// <summary>
    /// Общий балл
    /// </summary>
    [Required]
    public int TotalScore { get; set; }

    /// <summary>
    /// Максимально возможный балл для этой шкалы
    /// </summary>
    public int? MaxScore { get; set; }

    /// <summary>
    /// Детали оценки (JSON: {"feeding": 10, "bathing": 5, "dressing": 8, ...})
    /// </summary>
    [Required]
    [Column(TypeName = "jsonb")]
    public string Details { get; set; } = "{}";

    /// <summary>
    /// Интерпретация результата (String: "Heavy dependence", "Moderate dependence", "Mild dependence", "Independent")
    /// </summary>
    [MaxLength(200)]
    public string? Interpretation { get; set; }

    /// <summary>
    /// Дата и время оценки
    /// </summary>
    [Required]
    public DateTime AssessmentDate { get; set; }

    /// <summary>
    /// Кто провел оценку (Staff)
    /// </summary>
    [Required]
    public Guid AssessorId { get; set; }
    public Staff Assessor { get; set; } = null!;

    /// <summary>
    /// Комментарии к оценке
    /// </summary>
    [MaxLength(1000)]
    public string? Comments { get; set; }

    /// <summary>
    /// Связь с предыдущей оценкой (для отслеживания динамики)
    /// </summary>
    public Guid? PreviousAssessmentId { get; set; }
    public RehabScaleAssessment? PreviousAssessment { get; set; }

    /// <summary>
    /// Изменение балла по сравнению с предыдущей оценкой
    /// </summary>
    public int? ScoreChange { get; set; }
}







