using RehabCenter.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Schedule;

/// <summary>
/// DTO для создания назначения с множественными ресурсами
/// </summary>
public class CreateAppointmentWithResourcesDto
{
    [Required]
    public Guid PatientId { get; set; }
    
    public Guid? CourseId { get; set; }
    
    [Required]
    public Guid ServiceId { get; set; }
    
    [Required]
    public Guid StaffId { get; set; } // Для обратной совместимости - основной сотрудник
    
    /// <summary>
    /// Множественные сотрудники для назначения (для групповых занятий, комиссий)
    /// </summary>
    public List<AppointmentStaffRequestDto> StaffMembers { get; set; } = new();
    
    /// <summary>
    /// Основной ресурс (для обратной совместимости)
    /// </summary>
    public Guid? PrimaryResourceId { get; set; }
    
    /// <summary>
    /// Множественные ресурсы для назначения
    /// </summary>
    public List<AppointmentResourceRequestDto> Resources { get; set; } = new();
    
    [Required]
    public RehabFormType FormType { get; set; }
    
    [Required]
    public DateTime ScheduledDateTime { get; set; }
    
    public int DurationMinutes { get; set; } = 30;
    
    public string? Notes { get; set; }
    
    // Для мобильных бригад
    public string? LocationAddress { get; set; }
    public double? LocationLatitude { get; set; }
    public double? LocationLongitude { get; set; }
    public Guid? MobileBrigadeId { get; set; }
    
    /// <summary>
    /// Автоматически оптимизировать назначение ресурсов
    /// </summary>
    public bool AutoOptimizeResources { get; set; } = false;
    
    /// <summary>
    /// Предпочтительные ресурсы (если AutoOptimizeResources = true)
    /// </summary>
    public List<Guid>? PreferredResourceIds { get; set; }
    
    /// <summary>
    /// Правило повторения (RRULE строка, например: "FREQ=WEEKLY;BYDAY=MO,WE,FR")
    /// </summary>
    public string? RecurrenceRule { get; set; }
    
    /// <summary>
    /// Дата окончания повторений (альтернатива RecurrenceCount)
    /// </summary>
    public DateTime? RecurrenceEndDate { get; set; }
    
    /// <summary>
    /// Количество повторений (альтернатива RecurrenceEndDate)
    /// </summary>
    public int? RecurrenceCount { get; set; }
}

/// <summary>
/// Запрос на назначение ресурса
/// </summary>
public class AppointmentResourceRequestDto
{
    [Required]
    public Guid ResourceId { get; set; }
    
    /// <summary>
    /// Роль ресурса (Primary, Secondary, Optional)
    /// </summary>
    public string Role { get; set; } = "Primary";
    
    /// <summary>
    /// Время начала использования (если отличается от начала назначения)
    /// </summary>
    public DateTime? StartTime { get; set; }
    
    /// <summary>
    /// Время окончания использования (если отличается от окончания назначения)
    /// </summary>
    public DateTime? EndTime { get; set; }
    
    public string? Notes { get; set; }
}

/// <summary>
/// Запрос на назначение сотрудника
/// </summary>
public class AppointmentStaffRequestDto
{
    [Required]
    public Guid StaffId { get; set; }
    
    /// <summary>
    /// Роль сотрудника (Primary, Secondary, Assistant, Observer)
    /// </summary>
    public string Role { get; set; } = "Primary";
    
    /// <summary>
    /// Является ли этот сотрудник основным (для обратной совместимости)
    /// </summary>
    public bool IsPrimary { get; set; } = false;
    
    /// <summary>
    /// Заметки по участию сотрудника
    /// </summary>
    public string? Notes { get; set; }
}

/// <summary>
/// DTO для обновления назначения с ресурсами
/// </summary>
public class UpdateAppointmentWithResourcesDto
{
    public DateTime? ScheduledDateTime { get; set; }
    public int? DurationMinutes { get; set; }
    public Guid? StaffId { get; set; } // Для обратной совместимости - основной сотрудник
    public Guid? ServiceId { get; set; }
    public AppointmentStatus? Status { get; set; }
    public string? Notes { get; set; }
    
    /// <summary>
    /// Обновленные сотрудники (если null, сотрудники не изменяются)
    /// </summary>
    public List<AppointmentStaffRequestDto>? StaffMembers { get; set; }
    
    /// <summary>
    /// Обновленные ресурсы (если null, ресурсы не изменяются)
    /// </summary>
    public List<AppointmentResourceRequestDto>? Resources { get; set; }
    
    /// <summary>
    /// Автоматически оптимизировать при изменении
    /// </summary>
    public bool AutoOptimizeResources { get; set; } = false;
}


