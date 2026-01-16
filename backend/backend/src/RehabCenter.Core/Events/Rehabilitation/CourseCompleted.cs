namespace RehabCenter.Core.Events.Rehabilitation;

/// <summary>
/// Доменное событие: Курс реабилитации завершен
/// </summary>
public record CourseCompleted(
    Guid CourseId,
    DateTime EndDate,
    string? Result = null,
    string? OutcomeNotes = null,
    string? Recommendations = null,
    string? ReasonForChange = null,
    Guid? ChangedByStaffId = null)
{
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}


