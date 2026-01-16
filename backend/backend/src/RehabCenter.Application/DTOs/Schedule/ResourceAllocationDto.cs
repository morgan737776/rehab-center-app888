using RehabCenter.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Schedule;

/// <summary>
/// DTO для запроса оптимизации назначения ресурсов
/// </summary>
public class ResourceAllocationRequestDto
{
    [Required]
    public Guid ServiceId { get; set; }
    
    public DateTime? PreferredDateTime { get; set; }
    
    [Range(1, 480)]
    public int DurationMinutes { get; set; } = 30;
    
    public List<ResourceType>? RequiredResourceTypes { get; set; }
    
    public List<Guid>? PreferredResourceIds { get; set; }
    
    [Range(1, 30)]
    public int SearchRangeDays { get; set; } = 7;
    
    [Range(1, 20)]
    public int MaxSuggestions { get; set; } = 5;
}

/// <summary>
/// DTO для результата оптимизации назначения ресурсов
/// </summary>
public class ResourceAllocationResultDto
{
    public DateTime RecommendedDateTime { get; set; }
    
    public List<AllocatedResourceDto> AllocatedResources { get; set; } = new();
    
    /// <summary>
    /// Оценка качества (0-100)
    /// </summary>
    public int QualityScore { get; set; }
    
    /// <summary>
    /// Причины выбора этого времени
    /// </summary>
    public List<string> Reasons { get; set; } = new();
}

/// <summary>
/// DTO для назначенного ресурса
/// </summary>
public class AllocatedResourceDto
{
    public Guid ResourceId { get; set; }
    public string ResourceName { get; set; } = string.Empty;
    public ResourceType ResourceType { get; set; }
    public string Role { get; set; } = "Primary";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
}

/// <summary>
/// DTO для отображения ресурс-ориентированного календаря
/// </summary>
public class ResourceCalendarDto
{
    public DateTime Date { get; set; }
    public List<ResourceScheduleDto> Resources { get; set; } = new();
    public ResourceCalendarStatisticsDto Statistics { get; set; } = new();
}

/// <summary>
/// Статистика календаря ресурсов
/// </summary>
public class ResourceCalendarStatisticsDto
{
    public int TotalResources { get; set; }
    public int AvailableResources { get; set; }
    public int BusyResources { get; set; }
    public int MaintenanceResources { get; set; }
    public int TotalAppointments { get; set; }
    public double AverageOccupancy { get; set; }
}
