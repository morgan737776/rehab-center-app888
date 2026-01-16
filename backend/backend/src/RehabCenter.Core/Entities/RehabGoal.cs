using System.ComponentModel.DataAnnotations;
using RehabCenter.Core.Enums;
using RehabCenter.Core.Entities.Rehab;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Цель реабилитации - структурированная цель с использованием МКФ кодов
/// </summary>
public class RehabGoal : BaseEntity
{
    // Связь с планом реабилитации
    [Required]
    public Guid RehabPlanId { get; set; }
    public RehabPlan RehabPlan { get; set; } = null!;
    
    // Связь с кодом МКФ (ОБЯЗАТЕЛЬНО)
    [Required]
    public Guid ICFCodeId { get; set; }
    public ICFCode ICFCode { get; set; } = null!;
    
    // Тип цели
    [Required]
    public GoalType Type { get; set; } = GoalType.ShortTerm;
    
    // Оценки по МКФ (0-4 балла)
    [Required]
    [Range(0, 4)]
    public int InitialValue { get; set; } // Начальное значение
    
    [Required]
    [Range(0, 4)]
    public int TargetValue { get; set; } // Целевое значение
    
    [Range(0, 4)]
    public int? CurrentValue { get; set; } // Текущее значение (обновляется при оценках)
    
    // Срок достижения цели
    public DateTime? Deadline { get; set; }
    
    // Описание цели (дополнительно к МКФ коду)
    [MaxLength(1000)]
    public string? Description { get; set; }
    
    // Статус достижения
    public bool IsAchieved { get; set; } = false;
    
    public DateTime? AchievedDate { get; set; }
    
    // Связь с метрикой прогресса (если есть)
    public Guid? ProgressMetricId { get; set; }
    public ProgressMetric? ProgressMetric { get; set; }
    
    // Связь с социальной заявкой (если создана автоматически)
    public Guid? SocialRequestId { get; set; }
    public SocialRequest? SocialRequest { get; set; }

    // SMART критерии (S.M.A.R.T описание цели)
    /// <summary>
    /// Specific (Конкретная) - конкретное описание цели
    /// </summary>
    [MaxLength(500)]
    public string? SmartSpecific { get; set; }

    /// <summary>
    /// Measurable (Измеримая) - как измеряется достижение
    /// </summary>
    [MaxLength(500)]
    public string? SmartMeasurable { get; set; }

    /// <summary>
    /// Achievable (Достижимая) - реалистичность цели
    /// </summary>
    [MaxLength(500)]
    public string? SmartAchievable { get; set; }

    /// <summary>
    /// Relevant (Релевантная) - значимость для пациента
    /// </summary>
    [MaxLength(500)]
    public string? SmartRelevant { get; set; }

    /// <summary>
    /// Time-bound (Ограниченная по времени) - срок достижения
    /// </summary>
    [MaxLength(500)]
    public string? SmartTimeBound { get; set; }

    // Домен МКФ (для быстрого доступа)
    /// <summary>
    /// Домен МКФ (b, s, d, e) - извлекается из ICFCode.Category
    /// </summary>
    [MaxLength(10)]
    public string? IcfDomain { get; set; }

    // Ответственный член МДБ
    /// <summary>
    /// ID сотрудника, ответственного за достижение цели
    /// </summary>
    public Guid? ResponsibleStaffId { get; set; }
    public Staff? ResponsibleStaff { get; set; }

    // Связь с МДБ встречами (где обсуждалась цель)
    public ICollection<MdtMeeting> MdtMeetings { get; set; } = new List<MdtMeeting>();
}



