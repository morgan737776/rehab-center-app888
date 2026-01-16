using MediatR;

namespace RehabCenter.Application.Events;

/// <summary>
/// Notification для MediatR: Пациент удален
/// </summary>
public class PatientDeletedNotification : INotification
{
    public Guid PatientId { get; }
    public string FullName { get; }
    public DateTime DeletedAt { get; }

    public PatientDeletedNotification(Guid patientId, string fullName, DateTime deletedAt)
    {
        PatientId = patientId;
        FullName = fullName;
        DeletedAt = deletedAt;
    }
}

