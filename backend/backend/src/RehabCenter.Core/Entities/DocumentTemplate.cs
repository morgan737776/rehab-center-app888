namespace RehabCenter.Core.Entities;

/// <summary>
/// Шаблон документа для генерации справок и отчётов
/// </summary>
public class DocumentTemplate : BaseEntity
{
    public string Name { get; set; } = string.Empty; // Название шаблона
    public string Category { get; set; } = string.Empty; // Категория: Справка, Выписка, Отчёт и т.д.
    public string TemplateContent { get; set; } = string.Empty; // Содержимое шаблона (HTML/XML/JSON)
    public string TemplateType { get; set; } = "HTML"; // Тип шаблона: HTML, XML, JSON, Razor
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    
    // Поля шаблона (JSON)
    public string? FieldsJson { get; set; } // Описание полей для заполнения
    
    // Автоматическая генерация
    public bool AutoGenerate { get; set; } // Автоматически генерировать при событиях
    public string? TriggerEvent { get; set; } // Событие-триггер (например: "course_completed")
}

/// <summary>
/// Генерированный документ на основе шаблона
/// </summary>
public class GeneratedDocument : BaseEntity
{
    public Guid TemplateId { get; set; }
    public DocumentTemplate Template { get; set; } = null!;
    
    public Guid? PatientId { get; set; }
    public Patient? Patient { get; set; }
    
    public Guid? CourseId { get; set; }
    public RehabilitationCourse? Course { get; set; }
    
    public string DocumentType { get; set; } = string.Empty; // Тип: Справка, Выписка и т.д.
    public string DocumentNumber { get; set; } = string.Empty; // Номер документа
    
    // Данные для подстановки (JSON)
    public string? DataJson { get; set; }
    
    // Сгенерированный контент
    public string GeneratedContent { get; set; } = string.Empty; // HTML/PDF content
    
    // Электронная подпись
    public bool IsSigned { get; set; } = false;
    public DateTime? SignedDate { get; set; }
    public Guid? SignedByStaffId { get; set; }
    public Staff? SignedByStaff { get; set; }
    public string? DigitalSignature { get; set; } // Цифровая подпись (Base64)
    public string? SigningMethod { get; set; } // Метод подписания: Digital, Qualified, Enhanced
    public byte[]? SignedDocumentContent { get; set; } // Подписанный документ (PDF/DOCX)
    
    // Связанный файл документа
    public Guid? DocumentFileId { get; set; }
    public Document? DocumentFile { get; set; }
}


