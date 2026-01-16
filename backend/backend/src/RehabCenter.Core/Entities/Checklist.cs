namespace RehabCenter.Core.Entities;

/// <summary>
/// Чек-лист для контроля качества
/// </summary>
public class Checklist : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty; // Процедура, Аудит, Комплаенс
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
    
    // Навигационные свойства
    public ICollection<ChecklistItem> Items { get; set; } = new List<ChecklistItem>();
    public ICollection<ChecklistCompletion> Completions { get; set; } = new List<ChecklistCompletion>();
}

/// <summary>
/// Пункт чек-листа
/// </summary>
public class ChecklistItem : BaseEntity
{
    public Guid ChecklistId { get; set; }
    public Checklist Checklist { get; set; } = null!;
    
    public int Order { get; set; } // Порядок отображения
    public string Question { get; set; } = string.Empty; // Вопрос/Пункт
    public string ItemType { get; set; } = "YesNo"; // YesNo, Rating, Text, File
    public bool IsRequired { get; set; } = true;
    public string? OptionsJson { get; set; } // JSON с вариантами ответов (для типов с выбором)
}

/// <summary>
/// Выполнение чек-листа
/// </summary>
public class ChecklistCompletion : BaseEntity
{
    public Guid ChecklistId { get; set; }
    public Checklist Checklist { get; set; } = null!;
    
    // Связь с объектом проверки
    public Guid? PatientId { get; set; }
    public Patient? Patient { get; set; }
    
    public Guid? AppointmentId { get; set; }
    public Appointment? Appointment { get; set; }
    
    public Guid? CourseId { get; set; }
    public RehabilitationCourse? Course { get; set; }
    
    // Выполнение
    public DateTime CompletedAt { get; set; } = DateTime.UtcNow;
    public Guid CompletedByStaffId { get; set; }
    public Staff CompletedByStaff { get; set; } = null!;
    
    public int Score { get; set; } // Общий балл
    public int MaxScore { get; set; } // Максимальный балл
    public string? Notes { get; set; }
    
    // Навигационные свойства
    public ICollection<ChecklistItemCompletion> ItemCompletions { get; set; } = new List<ChecklistItemCompletion>();
}

/// <summary>
/// Ответ на пункт чек-листа
/// </summary>
public class ChecklistItemCompletion : BaseEntity
{
    public Guid CompletionId { get; set; }
    public ChecklistCompletion Completion { get; set; } = null!;
    
    public Guid ChecklistItemId { get; set; }
    public ChecklistItem ChecklistItem { get; set; } = null!;
    
    public string Answer { get; set; } = string.Empty; // Ответ (JSON для сложных типов)
    public int Score { get; set; } // Балл за этот пункт
    public string? Notes { get; set; }
}

/// <summary>
/// Аудит процедур и процессов
/// </summary>
public class AuditLogEntry : BaseEntity
{
    public string AuditType { get; set; } = string.Empty; // Процедура, Комплаенс, Безопасность
    public string EntityType { get; set; } = string.Empty; // Тип сущности (Appointment, Patient, etc.)
    public Guid? EntityId { get; set; } // ID проверяемой сущности
    
    public Guid AuditedByStaffId { get; set; }
    public Staff AuditedByStaff { get; set; } = null!;
    
    public DateTime AuditDate { get; set; } = DateTime.UtcNow;
    public string Result { get; set; } = string.Empty; // Pass, Fail, Warning
    public string? Findings { get; set; } // Результаты аудита
    public string? Recommendations { get; set; }
    
    // Связь с чек-листом (если аудит проведён по чек-листу)
    public Guid? ChecklistCompletionId { get; set; }
    public ChecklistCompletion? ChecklistCompletion { get; set; }
}


