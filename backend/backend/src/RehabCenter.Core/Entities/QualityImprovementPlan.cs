namespace RehabCenter.Core.Entities;

/// <summary>
/// План улучшения качества
/// </summary>
public class QualityImprovementPlan : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Превентивный, Корректирующий, Улучшающий
    
    // Цели и целевые показатели
    public string Goal { get; set; } = string.Empty;
    public Guid? TargetIndicatorId { get; set; } // Показатель, который нужно улучшить
    public QualityIndicator? TargetIndicator { get; set; }
    public decimal? TargetValue { get; set; } // Целевое значение показателя
    
    // Сроки
    public DateTime StartDate { get; set; } = DateTime.UtcNow;
    public DateTime? PlannedEndDate { get; set; }
    public DateTime? ActualEndDate { get; set; }
    
    // Статус
    public string Status { get; set; } = "Planning"; // Planning, InProgress, OnHold, Completed, Cancelled
    public decimal? Progress { get; set; } // Прогресс в процентах (0-100)
    
    // Ответственность
    public Guid ResponsibleStaffId { get; set; }
    public Staff ResponsibleStaff { get; set; } = null!;
    
    public Guid CreatedByStaffId { get; set; }
    public Staff CreatedByStaff { get; set; } = null!;
    
    // Бюджет (если требуется)
    public decimal? Budget { get; set; }
    public decimal? ActualCost { get; set; }
    
    // Приоритет
    public string Priority { get; set; } = "Medium"; // Low, Medium, High, Critical
    
    // Результаты
    public string? Results { get; set; } // Достигнутые результаты
    public string? LessonsLearned { get; set; } // Извлеченные уроки
    
    // Навигационные свойства
    public ICollection<QualityImprovementAction> Actions { get; set; } = new List<QualityImprovementAction>();
    public ICollection<QualityIncident> RelatedIncidents { get; set; } = new List<QualityIncident>();
}

/// <summary>
/// Действие в плане улучшения
/// </summary>
public class QualityImprovementAction : BaseEntity
{
    public Guid ImprovementPlanId { get; set; }
    public QualityImprovementPlan ImprovementPlan { get; set; } = null!;
    
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    
    public int Order { get; set; } // Порядок выполнения
    public string Status { get; set; } = "NotStarted"; // NotStarted, InProgress, Completed, Skipped, Blocked
    
    public DateTime? PlannedStartDate { get; set; }
    public DateTime? PlannedEndDate { get; set; }
    public DateTime? ActualStartDate { get; set; }
    public DateTime? ActualEndDate { get; set; }
    
    public Guid? AssignedToStaffId { get; set; }
    public Staff? AssignedToStaff { get; set; }
    
    public string? Notes { get; set; }
    public string? Outcome { get; set; } // Результат выполнения
}





