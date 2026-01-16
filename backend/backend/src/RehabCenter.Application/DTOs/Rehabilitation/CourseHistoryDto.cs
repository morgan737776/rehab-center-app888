namespace RehabCenter.Application.DTOs.Rehabilitation;

/// <summary>
/// DTO для истории событий курса реабилитации
/// </summary>
public class CourseHistoryDto
{
    public Guid CourseId { get; set; }
    public Guid PatientId { get; set; }
    public List<EventHistoryItemDto> Events { get; set; } = new();
}

/// <summary>
/// DTO для элемента истории события
/// </summary>
public class EventHistoryItemDto
{
    public Guid EventId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    
    // Улучшенные поля для фронтенда
    public string Icon { get; set; } = string.Empty; // Ключевое слово для иконки ('play', 'flag', 'trending_up', 'check', и т.д.)
    public string DoctorName { get; set; } = string.Empty; // Имя сотрудника
    public string Description { get; set; } = string.Empty; // Краткое описание события, понятное человеку
    
    // Дополнительная информация для аудита
    public string? ChangedBy { get; set; }
    public Guid? ChangedByStaffId { get; set; }
    public string? ReasonForChange { get; set; }
    
    // Дополнительные данные события (для расширенной информации)
    public object? Data { get; set; }
    public Dictionary<string, object>? Metadata { get; set; }
}

