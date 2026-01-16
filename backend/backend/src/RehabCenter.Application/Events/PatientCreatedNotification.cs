using MediatR;

namespace RehabCenter.Application.Events;

/// <summary>
/// Notification для MediatR (обертка над Domain Event)
/// </summary>
public class PatientCreatedNotification : INotification
{
    public Guid PatientId { get; }
    public string FirstName { get; }
    public string LastName { get; }
    public DateTime CreatedAt { get; }

    public PatientCreatedNotification(Core.Events.PatientCreatedEvent domainEvent)
    {
        PatientId = domainEvent.PatientId;
        FirstName = domainEvent.FirstName;
        LastName = domainEvent.LastName;
        CreatedAt = domainEvent.CreatedAt;
    }
}

