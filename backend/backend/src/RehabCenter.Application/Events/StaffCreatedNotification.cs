using MediatR;

namespace RehabCenter.Application.Events;

/// <summary>
/// Notification для MediatR: Сотрудник создан
/// </summary>
public class StaffCreatedNotification : INotification
{
    public Guid StaffId { get; }
    public string FullName { get; }
    public string Position { get; }
    public DateTime CreatedAt { get; }

    public StaffCreatedNotification(Guid staffId, string fullName, string position, DateTime createdAt)
    {
        StaffId = staffId;
        FullName = fullName;
        Position = position;
        CreatedAt = createdAt;
    }
}

