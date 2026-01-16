using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Schedule;

/// <summary>
/// DTO для проверки доступности ресурса
/// </summary>
public class ResourceAvailabilityDto
{
    public Guid ResourceId { get; set; }
    public string ResourceName { get; set; } = string.Empty;
    public ResourceType ResourceType { get; set; }
    public ResourceAvailabilityStatus CurrentStatus { get; set; }
    
    /// <summary>
    /// Доступен ли ресурс в указанное время
    /// </summary>
    public bool IsAvailable { get; set; }
    
    /// <summary>
    /// Причина недоступности (если IsAvailable = false)
    /// </summary>
    public string? UnavailabilityReason { get; set; }
    
    /// <summary>
    /// Конфликтующие назначения
    /// </summary>
    public List<ConflictAppointmentDto> Conflicts { get; set; } = new();
    
    /// <summary>
    /// Ближайшие доступные слоты
    /// </summary>
    public List<AvailableSlotDto> AvailableSlots { get; set; } = new();
}

/// <summary>
/// Конфликтующее назначение
/// </summary>
public class ConflictAppointmentDto
{
    public Guid AppointmentId { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public AppointmentStatus Status { get; set; }
}

/// <summary>
/// Доступный временной слот
/// </summary>
public class AvailableSlotDto
{
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public string Priority { get; set; } = "medium"; // high, medium, low
    public string? Reason { get; set; }
}

/// <summary>
/// Запрос на проверку доступности ресурсов
/// </summary>
public class CheckResourceAvailabilityRequestDto
{
    public List<Guid> ResourceIds { get; set; } = new();
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public Guid? ExcludeAppointmentId { get; set; }
}

/// <summary>
/// Ответ на проверку доступности нескольких ресурсов
/// </summary>
public class ResourceAvailabilityResponseDto
{
    public List<ResourceAvailabilityDto> Resources { get; set; } = new();
    public bool AllAvailable { get; set; }
    public List<string> UnavailableResourceNames { get; set; } = new();
}


