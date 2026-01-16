using MediatR;

namespace RehabCenter.Application.Events;

/// <summary>
/// Notification для MediatR: Сотрудник удален
/// </summary>
public class StaffDeletedNotification : INotification
{
    public Guid StaffId { get; }
    public string FullName { get; }
    public DateTime DeletedAt { get; }

    public StaffDeletedNotification(Guid staffId, string fullName, DateTime deletedAt)
    {
        StaffId = staffId;
        FullName = fullName;
        DeletedAt = deletedAt;
    }
}

