namespace RehabCenter.Core.Entities;

/// <summary>
/// Инцидент качества (несоответствие, жалоба, событие)
/// </summary>
public class QualityIncident : BaseEntity
{
    public string IncidentNumber { get; set; } = string.Empty; // Номер инцидента (автогенерация)
    public string Type { get; set; } = string.Empty; // Жалоба, Несоответствие, Инцидент безопасности, Ошибка в лечении, Нарушение протокола
    
    // Описание
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Severity { get; set; } = "Medium"; // Low, Medium, High, Critical
    
    // Связь с объектами
    public Guid? PatientId { get; set; }
    public Patient? Patient { get; set; }
    
    public Guid? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    
    public Guid? CourseId { get; set; }
    public RehabilitationCourse? Course { get; set; }
    
    public Guid? StaffId { get; set; } // Связанный сотрудник (если применимо)
    public Staff? Staff { get; set; }
    
    // Регистрация
    public DateTime IncidentDate { get; set; } = DateTime.UtcNow;
    public DateTime? DetectedAt { get; set; } // Когда обнаружен
    public Guid RegisteredByStaffId { get; set; }
    public Staff RegisteredByStaff { get; set; } = null!;
    
    // Статус обработки
    public string Status { get; set; } = "New"; // New, InProgress, UnderReview, Resolved, Closed, Rejected
    public string? Resolution { get; set; } // Решение/Действия
    public DateTime? ResolvedAt { get; set; }
    public Guid? ResolvedByStaffId { get; set; }
    public Staff? ResolvedByStaff { get; set; }
    
    // Категоризация
    public string? Category { get; set; } // Категория (Лечение, Безопасность, Сервис, Документация и т.д.)
    public string? RootCause { get; set; } // Первопричина
    public string? CorrectiveAction { get; set; } // Корректирующие действия
    public string? PreventiveAction { get; set; } // Предупреждающие действия
    
    // Связь с планом улучшения
    public Guid? ImprovementPlanId { get; set; }
    public QualityImprovementPlan? ImprovementPlan { get; set; }
    
    // Файлы и вложения
    public string? AttachmentsJson { get; set; } // JSON массив путей к файлам
    
    // Навигационные свойства
    public ICollection<QualityIncidentComment> Comments { get; set; } = new List<QualityIncidentComment>();
    public ICollection<QualityIncidentHistory> History { get; set; } = new List<QualityIncidentHistory>();
}

/// <summary>
/// Комментарий к инциденту
/// </summary>
public class QualityIncidentComment : BaseEntity
{
    public Guid QualityIncidentId { get; set; }
    public QualityIncident QualityIncident { get; set; } = null!;
    
    public Guid AuthorStaffId { get; set; }
    public Staff AuthorStaff { get; set; } = null!;
    
    public string Comment { get; set; } = string.Empty;
    public bool IsInternal { get; set; } = true; // Внутренний комментарий или видимый пациенту
}

/// <summary>
/// История изменений статуса инцидента
/// </summary>
public class QualityIncidentHistory : BaseEntity
{
    public Guid QualityIncidentId { get; set; }
    public QualityIncident QualityIncident { get; set; } = null!;
    
    public string Action { get; set; } = string.Empty; // StatusChanged, CommentAdded, Assigned, etc.
    public string? OldValue { get; set; }
    public string? NewValue { get; set; }
    public string? Description { get; set; }
    
    public Guid ChangedByStaffId { get; set; }
    public Staff ChangedByStaff { get; set; } = null!;
    
    public DateTime ChangedAt { get; set; } = DateTime.UtcNow;
}





