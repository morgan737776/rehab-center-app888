namespace RehabCenter.Application.DTOs.Schedule;

/// <summary>
/// DTO для чтения из Materialized View ScheduleAppointmentsView
/// Используется для быстрого получения расписания без сложных Join'ов
/// </summary>
public class ScheduleAppointmentViewDto
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string PatientFullName { get; set; } = string.Empty;
    public Guid? StaffId { get; set; }
    public string? StaffFullName { get; set; }
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public DateTime ScheduledDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public int Status { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public string? RoomNames { get; set; }
    public string? EquipmentNames { get; set; }
}

