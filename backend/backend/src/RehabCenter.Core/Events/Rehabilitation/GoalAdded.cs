namespace RehabCenter.Core.Events.Rehabilitation;

/// <summary>
/// Доменное событие: Добавлена цель реабилитации
/// </summary>
public record GoalAdded(
    Guid CourseId,
    Guid GoalId,
    string Description,
    string? IcfCode,
    int InitialValue,
    int TargetValue,
    DateTime? Deadline = null,
    string? ReasonForChange = null,
    Guid? ChangedByStaffId = null)
{
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}


