using DotNetCore.CAP;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using RehabCenter.Application.Events;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Core.Enums;
using RehabCenter.Core.Entities;
using ApplicationEmailService = RehabCenter.Application.Services.Interfaces.IEmailService;
using CoreEmailService = RehabCenter.Core.Services.IEmailService;
using RehabCenter.Application.Services;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.Application.Subscribers;

/// <summary>
/// CAP Subscribers для обработки фоновых задач (замена Hangfire jobs)
/// </summary>
public class AppointmentReminderSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<AppointmentReminderSubscriber> _logger;
    private readonly RehabCenter.Core.Services.IEmailService? _emailService;

    public AppointmentReminderSubscriber(
        RehabCenterDbContext context,
        ILogger<AppointmentReminderSubscriber> logger,
        IServiceProvider serviceProvider)
    {
        _context = context;
        _logger = logger;
        _emailService = serviceProvider.GetService<RehabCenter.Core.Services.IEmailService>();
    }

    [CapSubscribe("appointment.reminder", Group = "appointments")]
    public async Task HandleAppointmentReminder(AppointmentReminderEvent @event)
    {
        _logger.LogInformation("Processing appointment reminder for appointment {AppointmentId}", @event.AppointmentId);

        try
        {
            if (!string.IsNullOrEmpty(@event.PatientEmail) && _emailService != null)
            {
                await _emailService.SendAppointmentReminderAsync(
                    @event.PatientEmail,
                    @event.PatientName,
                    @event.ScheduledDateTime,
                    @event.ServiceName
                );

                _logger.LogInformation(
                    "Sent reminder to {Email} for appointment at {Time}",
                    @event.PatientEmail,
                    @event.ScheduledDateTime
                );
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send reminder for appointment {AppointmentId}", @event.AppointmentId);
            throw; // CAP автоматически повторит при ошибке
        }
    }
}

/// <summary>
/// Subscriber для обновления статусов курсов
/// </summary>
public class UpdateCourseStatusesSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<UpdateCourseStatusesSubscriber> _logger;

    public UpdateCourseStatusesSubscriber(
        RehabCenterDbContext context,
        ILogger<UpdateCourseStatusesSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("course.status.update")]
    public async Task HandleUpdateCourseStatuses(UpdateCourseStatusesEvent @event)
    {
        _logger.LogInformation("Updating course statuses for date {Date}", @event.Date);

        var today = @event.Date.Date;

        var coursesToComplete = await _context.RehabilitationCourses
            .Where(c => c.Status == CourseStatus.Active &&
                   c.PlannedEndDate.HasValue &&
                   c.PlannedEndDate.Value < today)
            .ToListAsync();

        foreach (var course in coursesToComplete)
        {
            course.Status = CourseStatus.Completed;
            course.EndDate = course.PlannedEndDate;
            _logger.LogInformation("Completed course {CourseId}", course.Id);
        }

        if (coursesToComplete.Any())
        {
            await _context.SaveChangesAsync();
        }

        _logger.LogInformation("Updated {Count} courses", coursesToComplete.Count);
    }
}

/// <summary>
/// Subscriber для очистки старых журналов аудита
/// </summary>
public class CleanupAuditLogsSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<CleanupAuditLogsSubscriber> _logger;

    public CleanupAuditLogsSubscriber(
        RehabCenterDbContext context,
        ILogger<CleanupAuditLogsSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("audit.cleanup")]
    public async Task HandleCleanupAuditLogs(CleanupAuditLogsEvent @event)
    {
        _logger.LogInformation("Starting audit log cleanup with retention {Days} days", @event.RetentionDays);

        var retentionDate = DateTime.UtcNow.AddDays(-@event.RetentionDays);

        var logsToDelete = await _context.AuditLogs
            .Where(a => a.Timestamp < retentionDate)
            .ToListAsync();

        _context.AuditLogs.RemoveRange(logsToDelete);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted {Count} audit logs", logsToDelete.Count);
    }
}

/// <summary>
/// Subscriber для очистки старых уведомлений
/// </summary>
public class CleanupNotificationsSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<CleanupNotificationsSubscriber> _logger;

    public CleanupNotificationsSubscriber(
        RehabCenterDbContext context,
        ILogger<CleanupNotificationsSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("notifications.cleanup")]
    public async Task HandleCleanupNotifications(CleanupNotificationsEvent @event)
    {
        _logger.LogInformation("Starting notifications cleanup with retention {Days} days", @event.RetentionDays);

        var retentionDate = DateTime.UtcNow.AddDays(-@event.RetentionDays);

        var notificationsToDelete = await _context.Notifications
            .Where(n => n.CreatedAt < retentionDate && n.IsRead)
            .ToListAsync();

        _context.Notifications.RemoveRange(notificationsToDelete);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted {Count} notifications", notificationsToDelete.Count);
    }
}

/// <summary>
/// Subscriber для генерации ежедневного отчета
/// </summary>
public class GenerateDailyReportSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<GenerateDailyReportSubscriber> _logger;

    public GenerateDailyReportSubscriber(
        RehabCenterDbContext context,
        ILogger<GenerateDailyReportSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("report.daily")]
    public async Task HandleGenerateDailyReport(GenerateDailyReportEvent @event)
    {
        _logger.LogInformation("Generating daily report for date {Date}", @event.Date);

        var today = @event.Date.Date;
        var tomorrow = today.AddDays(1);

        var stats = new
        {
            Date = today,
            TotalAppointments = await _context.Appointments
                .CountAsync(a => a.ScheduledDateTime >= today && a.ScheduledDateTime < tomorrow),
            CompletedAppointments = await _context.Appointments
                .CountAsync(a => a.ScheduledDateTime >= today && a.ScheduledDateTime < tomorrow && 
                       a.Status == AppointmentStatus.Completed),
            ActivePatients = await _context.Patients.CountAsync(),
            ActiveCourses = await _context.RehabilitationCourses
                .CountAsync(c => c.Status == CourseStatus.Active),
            AvailableBeds = await _context.Beds
                .CountAsync(b => b.Status == BedStatus.Available)
        };

        _logger.LogInformation(
            "Daily report: {TotalAppointments} appointments, {CompletedAppointments} completed, " +
            "{ActivePatients} active patients, {ActiveCourses} active courses, {AvailableBeds} available beds",
            stats.TotalAppointments,
            stats.CompletedAppointments,
            stats.ActivePatients,
            stats.ActiveCourses,
            stats.AvailableBeds
        );
    }
}

/// <summary>
/// Subscriber для проверки истекающих сертификатов
/// </summary>
public class CheckExpiringCertificatesSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<CheckExpiringCertificatesSubscriber> _logger;

    public CheckExpiringCertificatesSubscriber(
        RehabCenterDbContext context,
        ILogger<CheckExpiringCertificatesSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("certificates.expiring.check")]
    public async Task HandleCheckExpiringCertificates(CheckExpiringCertificatesEvent @event)
    {
        _logger.LogInformation("Checking expiring certificates with warning {Days} days", @event.WarningDays);

        var thresholdDate = DateTime.Today.AddDays(@event.WarningDays);

        var staff = await _context.Staff
            .Where(s => s.IsActive && 
                   s.LicenseExpiryDate.HasValue &&
                   s.LicenseExpiryDate.Value <= thresholdDate)
            .ToListAsync();

        foreach (var member in staff)
        {
            _logger.LogWarning(
                "License expiring soon for {StaffName} on {ExpiryDate}",
                member.FullName,
                member.LicenseExpiryDate
            );
        }

        _logger.LogInformation("Found {Count} expiring certificates", staff.Count);
    }
}

/// <summary>
/// Subscriber для обработки создания пациента
/// </summary>
public class PatientCreatedSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<PatientCreatedSubscriber> _logger;

    public PatientCreatedSubscriber(
        RehabCenterDbContext context,
        ILogger<PatientCreatedSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("patient.created", Group = "patients")]
    public async Task HandlePatientCreated(PatientCreatedEvent @event)
    {
        _logger.LogInformation("Processing patient created event for PatientId: {PatientId}", @event.PatientId);

        try
        {
            // Можно добавить логику: отправка welcome email, создание начальной документации, etc.
            // Создаем уведомление в базе данных, если есть создатель
            if (@event.CreatedBy.HasValue)
            {
                var notification = new Core.Entities.Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = @event.CreatedBy.Value,
                    Title = "Новый пациент зарегистрирован",
                    Message = $"Пациент {@event.LastName} {@event.FirstName} успешно зарегистрирован в системе",
                    Type = "Info",
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                };
                
                _context.Notifications.Add(notification);
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation("Successfully processed patient.created event for PatientId: {PatientId}", @event.PatientId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process patient.created event for PatientId: {PatientId}", @event.PatientId);
            throw;
        }
    }
}

/// <summary>
/// Subscriber для обработки обновления пациента
/// </summary>
public class PatientUpdatedSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<PatientUpdatedSubscriber> _logger;

    public PatientUpdatedSubscriber(
        RehabCenterDbContext context,
        ILogger<PatientUpdatedSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("patient.updated", Group = "patients")]
    public async Task HandlePatientUpdated(PatientUpdatedEvent @event)
    {
        _logger.LogInformation("Processing patient updated event for PatientId: {PatientId}", @event.PatientId);

        try
        {
            // Можно добавить логику: синхронизация с внешними системами, обновление индексов, etc.
            _logger.LogInformation("Successfully processed patient.updated event for PatientId: {PatientId}", @event.PatientId);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process patient.updated event for PatientId: {PatientId}", @event.PatientId);
            throw;
        }
    }
}

/// <summary>
/// Subscriber для обработки создания назначения
/// </summary>
public class AppointmentCreatedSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<AppointmentCreatedSubscriber> _logger;
    private readonly ApplicationEmailService? _emailService;

    public AppointmentCreatedSubscriber(
        RehabCenterDbContext context,
        ILogger<AppointmentCreatedSubscriber> logger,
        IServiceProvider serviceProvider)
    {
        _context = context;
        _logger = logger;
        _emailService = serviceProvider.GetService<ApplicationEmailService>();
    }

    [CapSubscribe("appointment.created", Group = "appointments")]
    public async Task HandleAppointmentCreated(AppointmentCreatedEvent @event)
    {
        _logger.LogInformation("Processing appointment created event for AppointmentId: {AppointmentId}", @event.AppointmentId);

        try
        {
            // Получаем информацию о пациенте для отправки уведомления
            var patient = await _context.Patients.FindAsync(@event.PatientId);
            if (patient != null && !string.IsNullOrEmpty(patient.Email) && _emailService != null)
            {
                var service = await _context.Services.FindAsync(@event.ServiceId);
                var serviceName = service?.Name ?? "Услуга";
                var subject = "Подтверждение назначения";
                var body = $"Уважаемый(ая) {patient.FullName},<br/><br/>" +
                          $"Ваше назначение подтверждено:<br/>" +
                          $"Дата и время: {@event.ScheduledDateTime:dd.MM.yyyy HH:mm}<br/>" +
                          $"Услуга: {serviceName}<br/>" +
                          $"Продолжительность: {@event.DurationMinutes} минут";
                await _emailService.SendEmailAsync(patient.Email, subject, body);
            }

            _logger.LogInformation("Successfully processed appointment.created event for AppointmentId: {AppointmentId}", @event.AppointmentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process appointment.created event for AppointmentId: {AppointmentId}", @event.AppointmentId);
            throw;
        }
    }
}

/// <summary>
/// Subscriber для обработки обновления назначения
/// </summary>
public class AppointmentUpdatedSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<AppointmentUpdatedSubscriber> _logger;

    public AppointmentUpdatedSubscriber(
        RehabCenterDbContext context,
        ILogger<AppointmentUpdatedSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("appointment.updated", Group = "appointments")]
    public async Task HandleAppointmentUpdated(AppointmentUpdatedEvent @event)
    {
        _logger.LogInformation("Processing appointment updated event for AppointmentId: {AppointmentId}", @event.AppointmentId);

        try
        {
            // Можно добавить логику: отправка уведомлений об изменении, обновление календарей, etc.
            _logger.LogInformation("Successfully processed appointment.updated event for AppointmentId: {AppointmentId}", @event.AppointmentId);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process appointment.updated event for AppointmentId: {AppointmentId}", @event.AppointmentId);
            throw;
        }
    }
}

/// <summary>
/// Subscriber для обработки отмены назначения
/// </summary>
public class AppointmentCancelledSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<AppointmentCancelledSubscriber> _logger;
    private readonly ApplicationEmailService? _emailService;

    public AppointmentCancelledSubscriber(
        RehabCenterDbContext context,
        ILogger<AppointmentCancelledSubscriber> logger,
        IServiceProvider serviceProvider)
    {
        _context = context;
        _logger = logger;
        _emailService = serviceProvider.GetService<ApplicationEmailService>();
    }

    [CapSubscribe("appointment.cancelled", Group = "appointments")]
    public async Task HandleAppointmentCancelled(AppointmentCancelledEvent @event)
    {
        _logger.LogInformation("Processing appointment cancelled event for AppointmentId: {AppointmentId}", @event.AppointmentId);

        try
        {
            // Отправляем уведомление пациенту об отмене
            var patient = await _context.Patients.FindAsync(@event.PatientId);
            if (patient != null && !string.IsNullOrEmpty(patient.Email) && _emailService != null)
            {
                var subject = "Отмена назначения";
                var body = $"Уважаемый(ая) {patient.FullName},<br/><br/>" +
                          $"Ваше назначение отменено:<br/>" +
                          $"Дата и время: {@event.ScheduledDateTime:dd.MM.yyyy HH:mm}<br/>" +
                          (!string.IsNullOrEmpty(@event.CancellationReason) 
                              ? $"Причина: {@event.CancellationReason}<br/>" 
                              : "");
                await _emailService.SendEmailAsync(patient.Email, subject, body);
            }

            _logger.LogInformation("Successfully processed appointment.cancelled event for AppointmentId: {AppointmentId}", @event.AppointmentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process appointment.cancelled event for AppointmentId: {AppointmentId}", @event.AppointmentId);
            throw;
        }
    }
}

/// <summary>
/// Subscriber для обработки создания курса реабилитации
/// </summary>
public class RehabilitationCourseCreatedSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<RehabilitationCourseCreatedSubscriber> _logger;

    public RehabilitationCourseCreatedSubscriber(
        RehabCenterDbContext context,
        ILogger<RehabilitationCourseCreatedSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("rehabilitation.course.created", Group = "courses")]
    public async Task HandleCourseCreated(RehabilitationCourseCreatedEvent @event)
    {
        _logger.LogInformation("Processing rehabilitation course created event for CourseId: {CourseId}", @event.CourseId);

        try
        {
            // Можно добавить логику: создание начальной документации, планирование процедур, etc.
            _logger.LogInformation("Successfully processed rehabilitation.course.created event for CourseId: {CourseId}", @event.CourseId);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process rehabilitation.course.created event for CourseId: {CourseId}", @event.CourseId);
            throw;
        }
    }
}

/// <summary>
/// Subscriber для обработки обновления курса реабилитации
/// </summary>
public class RehabilitationCourseUpdatedSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<RehabilitationCourseUpdatedSubscriber> _logger;

    public RehabilitationCourseUpdatedSubscriber(
        RehabCenterDbContext context,
        ILogger<RehabilitationCourseUpdatedSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("rehabilitation.course.updated", Group = "courses")]
    public async Task HandleCourseUpdated(RehabilitationCourseUpdatedEvent @event)
    {
        _logger.LogInformation("Processing rehabilitation course updated event for CourseId: {CourseId}", @event.CourseId);

        try
        {
            // Можно добавить логику: обновление планов лечения, пересчет прогресса, etc.
            _logger.LogInformation("Successfully processed rehabilitation.course.updated event for CourseId: {CourseId}", @event.CourseId);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process rehabilitation.course.updated event for CourseId: {CourseId}", @event.CourseId);
            throw;
        }
    }
}

/// <summary>
/// Subscriber для обработки завершения курса реабилитации
/// </summary>
public class RehabilitationCourseCompletedSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<RehabilitationCourseCompletedSubscriber> _logger;
    private readonly ApplicationEmailService? _emailService;

    public RehabilitationCourseCompletedSubscriber(
        RehabCenterDbContext context,
        ILogger<RehabilitationCourseCompletedSubscriber> logger,
        IServiceProvider serviceProvider)
    {
        _context = context;
        _logger = logger;
        _emailService = serviceProvider.GetService<ApplicationEmailService>();
    }

    [CapSubscribe("rehabilitation.course.completed", Group = "courses")]
    public async Task HandleCourseCompleted(RehabilitationCourseCompletedEvent @event)
    {
        _logger.LogInformation("Processing rehabilitation course completed event for CourseId: {CourseId}", @event.CourseId);

        try
        {
            // Отправляем уведомление пациенту о завершении курса
            var patient = await _context.Patients.FindAsync(@event.PatientId);
            if (patient != null && !string.IsNullOrEmpty(patient.Email) && _emailService != null)
            {
                // Можно добавить отправку финального отчета по курсу
                _logger.LogInformation("Course completed for patient {PatientId}, email notification can be sent", @event.PatientId);
            }

            _logger.LogInformation("Successfully processed rehabilitation.course.completed event for CourseId: {CourseId}", @event.CourseId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process rehabilitation.course.completed event for CourseId: {CourseId}", @event.CourseId);
            throw;
        }
    }
}

/// <summary>
/// Subscriber для обработки создания сотрудника
/// </summary>
public class StaffCreatedSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<StaffCreatedSubscriber> _logger;

    public StaffCreatedSubscriber(
        RehabCenterDbContext context,
        ILogger<StaffCreatedSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("staff.created", Group = "staff")]
    public async Task HandleStaffCreated(StaffCreatedEvent @event)
    {
        _logger.LogInformation("Processing staff created event for StaffId: {StaffId}", @event.StaffId);

        try
        {
            // Можно добавить логику: создание учетной записи, отправка welcome email, etc.
            _logger.LogInformation("Successfully processed staff.created event for StaffId: {StaffId}", @event.StaffId);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process staff.created event for StaffId: {StaffId}", @event.StaffId);
            throw;
        }
    }
}

/// <summary>
/// Subscriber для обработки обновления сотрудника
/// </summary>
public class StaffUpdatedSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<StaffUpdatedSubscriber> _logger;

    public StaffUpdatedSubscriber(
        RehabCenterDbContext context,
        ILogger<StaffUpdatedSubscriber> logger)
    {
        _context = context;
        _logger = logger;
    }

    [CapSubscribe("staff.updated", Group = "staff")]
    public async Task HandleStaffUpdated(StaffUpdatedEvent @event)
    {
        _logger.LogInformation("Processing staff updated event for StaffId: {StaffId}", @event.StaffId);

        try
        {
            // Можно добавить логику: обновление расписаний, синхронизация с внешними системами, etc.
            _logger.LogInformation("Successfully processed staff.updated event for StaffId: {StaffId}", @event.StaffId);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process staff.updated event for StaffId: {StaffId}", @event.StaffId);
            throw;
        }
    }
}

/// <summary>
/// Subscriber для обработки подписания клинического документа
/// Выполняет биллинг и отправку уведомлений пациенту
/// </summary>
public class ClinicalDocumentSignedSubscriber : ICapSubscribe
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<ClinicalDocumentSignedSubscriber> _logger;
    private readonly IBillingService _billingService;
    private readonly INotificationService _notificationService;

    public ClinicalDocumentSignedSubscriber(
        RehabCenterDbContext context,
        ILogger<ClinicalDocumentSignedSubscriber> logger,
        IBillingService billingService,
        INotificationService notificationService)
    {
        _context = context;
        _logger = logger;
        _billingService = billingService;
        _notificationService = notificationService;
    }

    [CapSubscribe("clinical.document.signed", Group = "clinical")]
    public async Task HandleClinicalDocumentSigned(ClinicalDocumentSignedEvent @event)
    {
        _logger.LogInformation(
            "Processing clinical document signed event for DocumentId: {DocumentId}, EncounterId: {EncounterId}, PatientId: {PatientId}",
            @event.DocumentId, @event.EncounterId, @event.PatientId);

        try
        {
            // ⭐ БИЗНЕС-ЛОГИКА 1: БИЛЛИНГ
            await ProcessBillingAsync(@event);

            // ⭐ БИЗНЕС-ЛОГИКА 2: УВЕДОМЛЕНИЯ
            await ProcessNotificationsAsync(@event);

            _logger.LogInformation(
                "Successfully processed clinical.document.signed event for DocumentId: {DocumentId}",
                @event.DocumentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to process clinical.document.signed event for DocumentId: {DocumentId}",
                @event.DocumentId);
            throw; // CAP автоматически повторит при ошибке
        }
    }

    /// <summary>
    /// Обработка биллинга: создание начисления для платных услуг
    /// </summary>
    private async Task ProcessBillingAsync(ClinicalDocumentSignedEvent @event)
    {
        try
        {
            // Получаем Encounter с Appointment и Service
            var encounter = await _context.Encounters
                .Include(e => e.Appointment)
                    .ThenInclude(a => a != null ? a.Service : null!)
                .FirstOrDefaultAsync(e => e.Id == @event.EncounterId && !e.IsDeleted);

            if (encounter == null)
            {
                _logger.LogWarning("Encounter {EncounterId} not found. Skipping billing.", @event.EncounterId);
                return;
            }

            // Проверяем, есть ли связанный Appointment с платной услугой
            if (encounter.AppointmentId.HasValue && encounter.Appointment != null)
            {
                var appointment = encounter.Appointment;
                var service = appointment.Service;

                if (service != null && service.IsPaid && service.Price.HasValue)
                {
                    var description = $"Услуга: {service.Name}. Документ: {@event.DocumentTitle}";

                    var invoiceItemId = await _billingService.CreateInvoiceItemAsync(
                        @event.EncounterId,
                        encounter.AppointmentId,
                        service.Id,
                        service.Price.Value,
                        description);

                    if (invoiceItemId.HasValue)
                    {
                        _logger.LogInformation(
                            "Created invoice item {InvoiceItemId} for paid service {ServiceId} (Service: {ServiceName}, Price: {Price})",
                            invoiceItemId.Value, service.Id, service.Name, service.Price.Value);
                    }
                    else
                    {
                        _logger.LogInformation(
                            "Invoice item already exists for service {ServiceId}. Skipping billing.",
                            service.Id);
                    }
                }
                else
                {
                    _logger.LogDebug(
                        "Service {ServiceId} is not paid or has no price. Skipping billing.",
                        service?.Id);
                }
            }
            else
            {
                _logger.LogDebug(
                    "Encounter {EncounterId} has no associated Appointment. Skipping billing.",
                    @event.EncounterId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing billing for DocumentId: {DocumentId}, EncounterId: {EncounterId}",
                @event.DocumentId, @event.EncounterId);
            // Не пробрасываем исключение, чтобы не блокировать отправку уведомлений
        }
    }

    /// <summary>
    /// Обработка уведомлений: отправка пациенту о готовности документа
    /// </summary>
    private async Task ProcessNotificationsAsync(ClinicalDocumentSignedEvent @event)
    {
        try
        {
            // Получаем данные пациента
            var patient = await _context.Patients
                .FirstOrDefaultAsync(p => p.Id == @event.PatientId && !p.IsDeleted);

            if (patient == null)
            {
                _logger.LogWarning("Patient {PatientId} not found. Skipping notifications.", @event.PatientId);
                return;
            }

            // Формируем текст уведомления
            var notificationTitle = "Готово медицинское заключение";
            var notificationMessage = $"Врач {@event.StaffName} сформировал документ: {@event.DocumentTitle}. " +
                                     "Вы можете ознакомиться с ним в личном кабинете.";

            // Отправляем email, если есть
            if (!string.IsNullOrEmpty(patient.Email))
            {
                try
                {
                    await _notificationService.SendEmailAsync(
                        patient.Email,
                        notificationTitle,
                        notificationMessage,
                        isHtml: true);

                    _logger.LogInformation(
                        "Sent email notification to patient {PatientId} ({Email}) about document {DocumentId}",
                        @event.PatientId, patient.Email, @event.DocumentId);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Failed to send email to patient {PatientId} ({Email})",
                        @event.PatientId, patient.Email);
                }
            }

            // Отправляем SMS, если есть телефон
            if (!string.IsNullOrEmpty(patient.Phone))
            {
                try
                {
                    var smsMessage = $"Готово медицинское заключение: {@event.DocumentTitle}. " +
                                    "Ознакомьтесь в личном кабинете.";
                    await _notificationService.SendSmsAsync(patient.Phone, smsMessage);

                    _logger.LogInformation(
                        "Sent SMS notification to patient {PatientId} ({Phone}) about document {DocumentId}",
                        @event.PatientId, patient.Phone, @event.DocumentId);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Failed to send SMS to patient {PatientId} ({Phone})",
                        @event.PatientId, patient.Phone);
                }
            }

            // Создаем уведомление в БД, если у пациента есть аккаунт (ApplicationUser)
            // Ищем ApplicationUser по Email пациента
            var user = await _context.Set<ApplicationUser>()
                .FirstOrDefaultAsync(u => u.Email == patient.Email && u.IsActive);

            if (user != null)
            {
                var dbNotification = new Notification
                {
                    Id = Guid.NewGuid(),
                    UserId = user.Id,
                    Title = notificationTitle,
                    Message = notificationMessage,
                    Type = "ClinicalDocumentReady",
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                _context.Notifications.Add(dbNotification);
                await _context.SaveChangesAsync();

                _logger.LogInformation(
                    "Created database notification for user {UserId} about document {DocumentId}",
                    user.Id, @event.DocumentId);
            }
            else
            {
                _logger.LogDebug(
                    "No ApplicationUser found for patient {PatientId} (Email: {Email}). Skipping database notification.",
                    @event.PatientId, patient.Email);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing notifications for DocumentId: {DocumentId}, PatientId: {PatientId}",
                @event.DocumentId, @event.PatientId);
            // Не пробрасываем исключение, чтобы не блокировать обработку события
        }
    }
}

