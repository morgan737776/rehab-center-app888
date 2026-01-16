namespace RehabCenter.Core.Events.Rehabilitation;

/// <summary>
/// Доменное событие: Зафиксирован прогресс реабилитации
/// </summary>
public record ProgressRecorded(
    Guid CourseId,
    Guid MetricId,
    string MetricType,
    double Value,
    string? Observation = null,
    Guid? RecordedByStaffId = null,
    string? ReasonForChange = null)
{
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}


