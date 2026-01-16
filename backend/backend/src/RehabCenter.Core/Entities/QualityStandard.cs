namespace RehabCenter.Core.Entities;

/// <summary>
/// Стандарт качества (норматив, регламент, протокол)
/// </summary>
public class QualityStandard : BaseEntity
{
    public string Code { get; set; } = string.Empty; // Код стандарта
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    
    // Тип и источник
    public string Type { get; set; } = string.Empty; // Федеральный закон, Приказ МЗ, Локальный протокол, ГОСТ, ISO
    public string? RegulatorySource { get; set; } // Источник (например, "ФЗ-323", "Приказ МЗ РФ №...")
    public string? DocumentReference { get; set; } // Ссылка на документ
    
    // Версия и статус
    public string Version { get; set; } = "1.0";
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public bool IsActive { get; set; } = true;
    
    // Область применения
    public string Scope { get; set; } = string.Empty; // Клинические процедуры, Документооборот, Безопасность, и т.д.
    public string? ApplicableTo { get; set; } // К кому применим (врачи, медсестры, администрация)
    
    // Требования
    public string? RequirementsJson { get; set; } // JSON с требованиями стандарта
    public string? ComplianceCriteria { get; set; } // Критерии соответствия
    
    // Ответственность за соблюдение
    public Guid? ResponsibleStaffId { get; set; }
    public Staff? ResponsibleStaff { get; set; }
    
    // Навигационные свойства
    public ICollection<QualityIndicator> RelatedIndicators { get; set; } = new List<QualityIndicator>();
    public ICollection<ComplianceCheck> ComplianceChecks { get; set; } = new List<ComplianceCheck>();
}

/// <summary>
/// Проверка соответствия стандарту
/// </summary>
public class ComplianceCheck : BaseEntity
{
    public Guid QualityStandardId { get; set; }
    public QualityStandard QualityStandard { get; set; } = null!;
    
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Плановая, Внеплановая, По жалобе
    
    // Объект проверки
    public string EntityType { get; set; } = string.Empty; // Appointment, Patient, Course, Document, etc.
    public Guid? EntityId { get; set; }
    
    // Проведение проверки
    public DateTime CheckDate { get; set; } = DateTime.UtcNow;
    public Guid CheckedByStaffId { get; set; }
    public Staff CheckedByStaff { get; set; } = null!;
    
    // Результат
    public string Result { get; set; } = "Pending"; // Pending, Compliant, NonCompliant, Partial
    public string? Findings { get; set; } // Результаты проверки
    public string? Violations { get; set; } // Выявленные нарушения
    public string? Recommendations { get; set; } // Рекомендации
    
    // Действия
    public bool RequiresAction { get; set; } = false;
    public Guid? ImprovementPlanId { get; set; } // Связанный план улучшения
    public QualityImprovementPlan? ImprovementPlan { get; set; }
    
    public string? AttachmentsJson { get; set; } // Файлы-доказательства
}





