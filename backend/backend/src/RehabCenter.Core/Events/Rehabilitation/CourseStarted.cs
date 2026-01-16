namespace RehabCenter.Core.Events.Rehabilitation;

/// <summary>
/// Доменное событие: Курс реабилитации начат
/// </summary>
public record CourseStarted(
    Guid CourseId,
    Guid PatientId,
    DateTime StartDate,
    string Goal,
    Guid? RehabProgramId = null,
    string? ReasonForChange = null,
    Guid? ChangedByStaffId = null)
{
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;
}


