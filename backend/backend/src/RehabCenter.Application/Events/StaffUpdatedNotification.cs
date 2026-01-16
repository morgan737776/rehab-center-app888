using MediatR;

namespace RehabCenter.Application.Events;

/// <summary>
/// Notification для MediatR: Сотрудник обновлен
/// </summary>
public class StaffUpdatedNotification : INotification
{
    public Guid StaffId { get; }
    public DateTime UpdatedAt { get; }

    public StaffUpdatedNotification(Guid staffId, DateTime updatedAt)
    {
        StaffId = staffId;
        UpdatedAt = updatedAt;
    }
}

