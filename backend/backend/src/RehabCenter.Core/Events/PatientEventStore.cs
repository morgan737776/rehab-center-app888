namespace RehabCenter.Core.Events;

/// <summary>
/// Event Store для Patient (Event Sourcing)
/// Хранит все события, связанные с Patient
/// </summary>
public abstract class PatientEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public Guid PatientId { get; set; }
    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;
    public int Version { get; set; }
}

/// <summary>
/// Событие: Пациент создан
/// </summary>
public class PatientCreatedEventStore : PatientEvent
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime DateOfBirth { get; set; }
    public Enums.Gender Gender { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
}

/// <summary>
/// Событие: Пациент обновлен
/// </summary>
public class PatientUpdatedEventStore : PatientEvent
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? MiddleName { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public Enums.Gender? Gender { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public Dictionary<string, object>? ChangedFields { get; set; }
}

/// <summary>
/// Событие: Диагноз добавлен пациенту
/// </summary>
public class PatientDiagnosisAddedEvent : PatientEvent
{
    public Guid DiagnosisId { get; set; }
    public string DiagnosisCode { get; set; } = string.Empty;
    public string DiagnosisName { get; set; } = string.Empty;
    public DateTime DiagnosedAt { get; set; }
}

/// <summary>
/// Событие: Курс реабилитации начат
/// </summary>
public class PatientRehabilitationCourseStartedEvent : PatientEvent
{
    public Guid CourseId { get; set; }
    public Guid? RehabProgramId { get; set; }
    public DateTime StartDate { get; set; }
}

/// <summary>
/// Событие: Курс реабилитации завершен
/// </summary>
public class PatientRehabilitationCourseCompletedEvent : PatientEvent
{
    public Guid CourseId { get; set; }
    public DateTime EndDate { get; set; }
    public string? Outcome { get; set; }
}

/// <summary>
/// Событие: Назначение создано
/// </summary>
public class PatientAppointmentCreatedEvent : PatientEvent
{
    public Guid AppointmentId { get; set; }
    public Guid ServiceId { get; set; }
    public Guid StaffId { get; set; }
    public DateTime ScheduledDateTime { get; set; }
}

/// <summary>
/// Событие: Назначение выполнено
/// </summary>
public class PatientAppointmentCompletedEvent : PatientEvent
{
    public Guid AppointmentId { get; set; }
    public DateTime CompletedAt { get; set; }
    public string? Notes { get; set; }
}

/// <summary>
/// Событие: Пациент удален
/// </summary>
public class PatientDeletedEvent : PatientEvent
{
    public DateTime DeletedAt { get; set; }
    public string? Reason { get; set; }
}


