using MediatR;

namespace RehabCenter.Application.Events;

/// <summary>
/// Notification для MediatR: Пациент обновлен
/// </summary>
public class PatientUpdatedNotification : INotification
{
    public Guid PatientId { get; }
    public DateTime UpdatedAt { get; }

    public PatientUpdatedNotification(Guid patientId, DateTime updatedAt)
    {
        PatientId = patientId;
        UpdatedAt = updatedAt;
    }
}

