using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Core.Services;
using RehabCenter.Core.Enums;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Jobs;

public class HangfireJobs
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<HangfireJobs> _logger;
    private readonly IEmailService? _emailService;

    public HangfireJobs(
        RehabCenterDbContext context,
        ILogger<HangfireJobs> logger,
        IEmailService? emailService = null)
    {
        _context = context;
        _logger = logger;
        _emailService = emailService;
    }

    /// <summary>
    /// Ежедневная задача: отправка напоминаний о назначениях на завтра
    /// </summary>
    public async Task SendAppointmentRemindersAsync()
    {
        _logger.LogInformation("Starting appointment reminders job");

        var tomorrow = DateTime.Today.AddDays(1);
        var tomorrowEnd = tomorrow.AddDays(1);

        var appointments = await _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Service)
            .Where(a => a.ScheduledDateTime >= tomorrow && 
                   a.ScheduledDateTime < tomorrowEnd &&
                   a.Status == AppointmentStatus.Scheduled)
            .ToListAsync();

        _logger.LogInformation("Found {Count} appointments for tomorrow", appointments.Count);

        foreach (var appointment in appointments)
        {
            try
            {
                if (!string.IsNullOrEmpty(appointment.Patient.Email) && _emailService != null)
                {
                    await _emailService.SendAppointmentReminderAsync(
                        appointment.Patient.Email ?? string.Empty,
                        appointment.Patient.FullName ?? "Пациент",
                        appointment.ScheduledDateTime,
                        appointment.Service.Name
                    );

                    _logger.LogInformation(
                        "Sent reminder to {Email} for appointment at {Time}",
                        appointment.Patient.Email,
                        appointment.ScheduledDateTime
                    );
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, 
                    "Failed to send reminder for appointment {AppointmentId}",
                    appointment.Id
                );
            }
        }

        _logger.LogInformation("Completed appointment reminders job");
    }

    /// <summary>
    /// Ежедневная задача: проверка и обновление статусов курсов реабилитации
    /// </summary>
    public async Task UpdateCourseStatusesAsync()
    {
        _logger.LogInformation("Starting course status update job");

        var today = DateTime.Today;

        // Завершить курсы, у которых прошла дата окончания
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

        _logger.LogInformation(
            "Completed course status update job. Updated {Count} courses",
            coursesToComplete.Count
        );
    }

    /// <summary>
    /// Еженедельная задача: очистка старых журналов аудита
    /// </summary>
    public async Task CleanupOldAuditLogsAsync()
    {
        _logger.LogInformation("Starting audit log cleanup job");

        var retentionDate = DateTime.UtcNow.AddDays(-90); // Хранить 90 дней

        var logsToDelete = await _context.AuditLogs
            .Where(a => a.Timestamp < retentionDate)
            .ToListAsync();

        _context.AuditLogs.RemoveRange(logsToDelete);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Completed audit log cleanup job. Deleted {Count} logs",
            logsToDelete.Count
        );
    }

    /// <summary>
    /// Еженедельная задача: очистка старых уведомлений
    /// </summary>
    public async Task CleanupOldNotificationsAsync()
    {
        _logger.LogInformation("Starting notifications cleanup job");

        var retentionDate = DateTime.UtcNow.AddDays(-30); // Хранить 30 дней

        var notificationsToDelete = await _context.Notifications
            .Where(n => n.CreatedAt < retentionDate && n.IsRead)
            .ToListAsync();

        _context.Notifications.RemoveRange(notificationsToDelete);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Completed notifications cleanup job. Deleted {Count} notifications",
            notificationsToDelete.Count
        );
    }

    /// <summary>
    /// Ежедневная задача: генерация ежедневного отчета
    /// </summary>
    public async Task GenerateDailyReportAsync()
    {
        _logger.LogInformation("Starting daily report generation");

        var today = DateTime.Today;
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
                .CountAsync(b => b.Status == Core.Enums.BedStatus.Available)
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

        // Здесь можно отправить отчет по email администратору
    }

    /// <summary>
    /// Еженедельная задача: проверка истекающих сертификатов персонала
    /// </summary>
    public async Task CheckExpiringCertificatesAsync()
    {
        _logger.LogInformation("Starting certificate expiration check");

        var thresholdDate = DateTime.Today.AddDays(30); // Предупреждать за 30 дней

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

            // Создать уведомление или отправить email
        }

        _logger.LogInformation(
            "Completed certificate expiration check. Found {Count} expiring certificates",
            staff.Count
        );
    }

    /// <summary>
    /// Периодическая задача: обновление материализованных представлений для дашбордов
    /// Выполняется каждые 10 минут для обеспечения актуальности статистики
    /// </summary>
    public async Task RefreshMaterializedViewsAsync()
    {
        _logger.LogInformation("Starting materialized views refresh");

        try
        {
            // Обновляем все материализованные представления
            await _context.Database.ExecuteSqlRawAsync(
                "SELECT refresh_all_materialized_views()"
            );

            _logger.LogInformation("Successfully refreshed all materialized views");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh materialized views");
            
            // Пытаемся обновить каждое представление отдельно
            var views = new[]
            {
                "mv_ward_statistics",
                "mv_appointments_today",
                "mv_patient_statistics",
                "mv_rehabilitation_courses"
            };

            foreach (var viewName in views)
            {
                try
                {
                    await _context.Database.ExecuteSqlRawAsync(
                        $"REFRESH MATERIALIZED VIEW CONCURRENTLY {viewName}"
                    );
                    _logger.LogInformation("Refreshed materialized view: {ViewName}", viewName);
                }
                catch (Exception viewEx)
                {
                    _logger.LogWarning(viewEx, "Failed to refresh view: {ViewName}", viewName);
                }
            }
        }
    }
}















