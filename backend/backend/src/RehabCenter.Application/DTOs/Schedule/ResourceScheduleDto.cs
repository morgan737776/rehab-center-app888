using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Schedule;

/// <summary>
/// DTO для отображения расписания ресурса
/// </summary>
public class ResourceScheduleDto
{
    public Guid ResourceId { get; set; }
    public string ResourceName { get; set; } = string.Empty;
    public ResourceType ResourceType { get; set; }
    public ResourceAvailabilityStatus AvailabilityStatus { get; set; }
    public string? Location { get; set; }
    
    /// <summary>
    /// Назначения для этого ресурса
    /// </summary>
    public List<ResourceAppointmentDto> Appointments { get; set; } = new();
    
    /// <summary>
    /// Статистика загрузки
    /// </summary>
    public ResourceLoadStatisticsDto? LoadStatistics { get; set; }
}

/// <summary>
/// Назначение в контексте ресурса
/// </summary>
public class ResourceAppointmentDto
{
    public Guid AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public Guid StaffId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public DateTime ScheduledDateTime { get; set; }
    public DateTime EndDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public AppointmentStatus Status { get; set; }
    public string? Notes { get; set; }
    
    /// <summary>
    /// Другие ресурсы, используемые в этом назначении
    /// </summary>
    public List<ResourceInfoDto> OtherResources { get; set; } = new();
}

/// <summary>
/// Информация о ресурсе
/// </summary>
public class ResourceInfoDto
{
    public Guid ResourceId { get; set; }
    public string ResourceName { get; set; } = string.Empty;
    public ResourceType ResourceType { get; set; }
    public string Role { get; set; } = "Primary"; // Primary, Secondary, Optional
}

/// <summary>
/// Статистика загрузки ресурса
/// </summary>
public class ResourceLoadStatisticsDto
{
    public DateTime Date { get; set; }
    public int TotalSlots { get; set; }
    public int BookedSlots { get; set; }
    public int AvailableSlots { get; set; }
    public double OccupancyPercentage { get; set; }
    public TimeSpan TotalBookedTime { get; set; }
    public TimeSpan TotalAvailableTime { get; set; }
}


