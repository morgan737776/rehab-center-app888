using MediatR;

namespace RehabCenter.Application.Events;

/// <summary>
/// Notification для MediatR: Назначение создано
/// </summary>
public class AppointmentCreatedNotification : INotification
{
    public Guid AppointmentId { get; }
    public Guid PatientId { get; }
    public Guid StaffId { get; }
    public Guid? ServiceId { get; }
    public DateTime ScheduledDateTime { get; }
    public DateTime CreatedAt { get; }

    public AppointmentCreatedNotification(
        Guid appointmentId,
        Guid patientId,
        Guid staffId,
        Guid? serviceId,
        DateTime scheduledDateTime,
        DateTime createdAt)
    {
        AppointmentId = appointmentId;
        PatientId = patientId;
        StaffId = staffId;
        ServiceId = serviceId;
        ScheduledDateTime = scheduledDateTime;
        CreatedAt = createdAt;
    }
}

