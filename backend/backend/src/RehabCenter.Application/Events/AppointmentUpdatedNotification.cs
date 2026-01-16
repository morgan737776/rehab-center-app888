using MediatR;

namespace RehabCenter.Application.Events;

/// <summary>
/// Notification для MediatR: Назначение обновлено
/// </summary>
public class AppointmentUpdatedNotification : INotification
{
    public Guid AppointmentId { get; }
    public DateTime UpdatedAt { get; }

    public AppointmentUpdatedNotification(Guid appointmentId, DateTime updatedAt)
    {
        AppointmentId = appointmentId;
        UpdatedAt = updatedAt;
    }
}

