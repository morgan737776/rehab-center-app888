using MediatR;

namespace RehabCenter.Application.Events;

/// <summary>
/// Notification для MediatR: Назначение удалено
/// </summary>
public class AppointmentDeletedNotification : INotification
{
    public Guid AppointmentId { get; }
    public Guid PatientId { get; }
    public Guid StaffId { get; }
    public DateTime DeletedAt { get; }

    public AppointmentDeletedNotification(
        Guid appointmentId,
        Guid patientId,
        Guid staffId,
        DateTime deletedAt)
    {
        AppointmentId = appointmentId;
        PatientId = patientId;
        StaffId = staffId;
        DeletedAt = deletedAt;
    }
}

