namespace RehabCenter.Core.Events.Rehabilitation;

/// <summary>
/// Доменное событие: Изменена нагрузка курса реабилитации
/// </summary>
public record WorkloadChanged(
    Guid CourseId,
    string NewLevel,
    string Reason,
    Guid ChangedByStaffId)
{
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}


