using RehabCenter.Core.Enums;

namespace RehabCenter.Application.Events;

/// <summary>
/// CAP Events для распределенной обработки событий
/// </summary>

/// <summary>
/// Событие: Отправить напоминание о назначении
/// </summary>
public class AppointmentReminderEvent
{
    public Guid AppointmentId { get; set; }
    public string PatientEmail { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public DateTime ScheduledDateTime { get; set; }
    public string ServiceName { get; set; } = string.Empty;
}

/// <summary>
/// Событие: Обновить статусы курсов реабилитации
/// </summary>
public class UpdateCourseStatusesEvent
{
    public DateTime Date { get; set; }
}

/// <summary>
/// Событие: Очистка старых журналов аудита
/// </summary>
public class CleanupAuditLogsEvent
{
    public int RetentionDays { get; set; } = 90;
}

/// <summary>
/// Событие: Очистка старых уведомлений
/// </summary>
public class CleanupNotificationsEvent
{
    public int RetentionDays { get; set; } = 30;
}

/// <summary>
/// Событие: Генерация ежедневного отчета
/// </summary>
public class GenerateDailyReportEvent
{
    public DateTime Date { get; set; }
}

/// <summary>
/// Событие: Проверка истекающих сертификатов персонала
/// </summary>
public class CheckExpiringCertificatesEvent
{
    public int WarningDays { get; set; } = 30;
}

/// <summary>
/// Событие: Завершение случая обслуживания (Encounter Completed)
/// Используется для интеграции с BillingService через Outbox Pattern
/// </summary>
public class EncounterCompletedEvent
{
    public Guid EncounterId { get; set; }
    public Guid PatientId { get; set; }
    public Guid StaffId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public EncounterType EncounterType { get; set; }
    public decimal? TotalCost { get; set; }
    public List<EncounterCompletedService> Services { get; set; } = new();
    public DateTime CompletedAt { get; set; }
    public Guid CompletedByUserId { get; set; }
}

/// <summary>
/// Услуга, оказанная в рамках Encounter для биллинга
/// </summary>
public class EncounterCompletedService
{
    public Guid ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Quantity { get; set; } = 1;
    public DateTime? ServiceDate { get; set; }
}

/// <summary>
/// Событие: Выполнение клинического назначения (Clinical Order Executed)
/// Используется для интеграции с InventoryService через Outbox Pattern
/// </summary>
public class ClinicalOrderExecutedEvent
{
    public Guid OrderId { get; set; }
    public Guid ExecutionId { get; set; }
    public Guid EncounterId { get; set; }
    public Guid PatientId { get; set; }
    public OrderType OrderType { get; set; }
    public Guid? DrugId { get; set; }
    public string? DrugName { get; set; }
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public string Instructions { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    public DateTime ExecutedTime { get; set; }
    public Guid ExecutedByStaffId { get; set; }
    public string ExecutedByStaffName { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime ExecutedAt { get; set; }
}

/// <summary>
/// Событие: Создание нового пациента
/// </summary>
public class PatientCreatedEvent
{
    public Guid PatientId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public DateTime DateOfBirth { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
}

/// <summary>
/// Событие: Обновление пациента
/// </summary>
public class PatientUpdatedEvent
{
    public Guid PatientId { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}

/// <summary>
/// Событие: Создание нового назначения
/// </summary>
public class AppointmentCreatedEvent
{
    public Guid AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? StaffId { get; set; }
    public Guid ServiceId { get; set; }
    public DateTime ScheduledDateTime { get; set; }
    public int DurationMinutes { get; set; }
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
}

/// <summary>
/// Событие: Обновление назначения
/// </summary>
public class AppointmentUpdatedEvent
{
    public Guid AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? StaffId { get; set; }
    public DateTime? ScheduledDateTime { get; set; }
    public AppointmentStatus? Status { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}

/// <summary>
/// Событие: Отмена назначения
/// </summary>
public class AppointmentCancelledEvent
{
    public Guid AppointmentId { get; set; }
    public Guid PatientId { get; set; }
    public Guid? StaffId { get; set; }
    public DateTime ScheduledDateTime { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime CancelledAt { get; set; }
    public Guid? CancelledBy { get; set; }
}

/// <summary>
/// Событие: Создание курса реабилитации
/// </summary>
public class RehabilitationCourseCreatedEvent
{
    public Guid CourseId { get; set; }
    public Guid PatientId { get; set; }
    public RehabFormType FormType { get; set; }
    public string Diagnosis { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
}

/// <summary>
/// Событие: Обновление курса реабилитации
/// </summary>
public class RehabilitationCourseUpdatedEvent
{
    public Guid CourseId { get; set; }
    public Guid PatientId { get; set; }
    public CourseStatus? Status { get; set; }
    public DateTime? EndDate { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}

/// <summary>
/// Событие: Завершение курса реабилитации
/// </summary>
public class RehabilitationCourseCompletedEvent
{
    public Guid CourseId { get; set; }
    public Guid PatientId { get; set; }
    public DateTime EndDate { get; set; }
    public string? CompletionNotes { get; set; }
    public DateTime CompletedAt { get; set; }
    public Guid? CompletedBy { get; set; }
}

/// <summary>
/// Событие: Создание сотрудника
/// </summary>
public class StaffCreatedEvent
{
    public Guid StaffId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string Position { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
}

/// <summary>
/// Событие: Обновление сотрудника
/// </summary>
public class StaffUpdatedEvent
{
    public Guid StaffId { get; set; }
    public string? Position { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public DateTime UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}

/// <summary>
/// Событие: Создание мобильного визита
/// </summary>
public class MobileVisitCreatedEvent
{
    public Guid VisitId { get; set; }
    public Guid PatientId { get; set; }
    public Guid MobileBrigadeId { get; set; }
    public DateTime ScheduledDateTime { get; set; }
    public string? Address { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
}

/// <summary>
/// Событие: Завершение мобильного визита
/// </summary>
public class MobileVisitCompletedEvent
{
    public Guid VisitId { get; set; }
    public Guid PatientId { get; set; }
    public Guid MobileBrigadeId { get; set; }
    public DateTime CompletedAt { get; set; }
    public Guid? CompletedBy { get; set; }
}

/// <summary>
/// Событие: Подписание клинического документа (Clinical Document Signed)
/// Используется для автоматического создания записей в истории болезни и уведомлений
/// </summary>
public class ClinicalDocumentSignedEvent
{
    public Guid DocumentId { get; set; }
    public Guid EncounterId { get; set; }
    public Guid PatientId { get; set; }
    public Guid StaffId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public string DocumentTitle { get; set; } = string.Empty;
    public ClinicalDocumentType DocumentType { get; set; }
    public DateTime ExaminationDate { get; set; }
    public DateTime SignedAt { get; set; }
    public Guid SignedByStaffId { get; set; }
    public string? PrimaryDiagnosisICD10 { get; set; }
    public string? PrimaryDiagnosisDescription { get; set; }
    public int? BloodPressureSystolic { get; set; }
    public int? BloodPressureDiastolic { get; set; }
    public int? HeartRate { get; set; }
    public decimal? Temperature { get; set; }
    public int? RespiratoryRate { get; set; }
    public int? SpO2 { get; set; }
}


