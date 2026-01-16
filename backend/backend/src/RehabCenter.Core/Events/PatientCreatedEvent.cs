using MediatR;

namespace RehabCenter.Core.Events;

/// <summary>
/// Domain Event: Пациент создан
/// Используется для слабой связанности между модулями
/// Обработчики могут отправлять уведомления, синхронизировать данные и т.д.
/// </summary>
/// <summary>
/// Domain Event базовый класс (без зависимости от MediatR в Core)
/// </summary>
public class PatientCreatedEvent
{
    public Guid PatientId { get; }
    public string FirstName { get; }
    public string LastName { get; }
    public DateTime CreatedAt { get; }

    public PatientCreatedEvent(Guid patientId, string firstName, string lastName, DateTime createdAt)
    {
        PatientId = patientId;
        FirstName = firstName;
        LastName = lastName;
        CreatedAt = createdAt;
    }
}

