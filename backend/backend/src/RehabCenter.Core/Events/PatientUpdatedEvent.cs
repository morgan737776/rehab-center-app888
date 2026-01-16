namespace RehabCenter.Core.Events;

/// <summary>
/// Domain Event: Пациент обновлен
/// </summary>
public class PatientUpdatedEvent
{
    public Guid PatientId { get; }
    public DateTime UpdatedAt { get; }

    public PatientUpdatedEvent(Guid patientId, DateTime updatedAt)
    {
        PatientId = patientId;
        UpdatedAt = updatedAt;
    }
}

