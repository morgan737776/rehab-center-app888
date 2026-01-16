using DotNetCore.CAP;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using RehabCenter.Application.Events;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Core.Enums;

namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для планирования периодических задач через CAP (замена Hangfire RecurringJobs)
/// </summary>
public class ScheduledJobsService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ScheduledJobsService> _logger;
    private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(1);

    public ScheduledJobsService(
        IServiceProvider serviceProvider,
        ILogger<ScheduledJobsService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Даем время на запуск приложения
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var capPublisher = scope.ServiceProvider.GetRequiredService<ICapPublisher>();
                var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();

                var now = DateTime.UtcNow;
                var today = now.Date;
                var hour = now.Hour;
                var minute = now.Minute;

                // Ежедневно в 8:00 - отправка напоминаний о назначениях на завтра
                if (hour == 8 && minute == 0)
                {
                    await PublishAppointmentReminders(capPublisher, context);
                }

                // Ежедневно в 0:00 - обновление статусов курсов
                if (hour == 0 && minute == 0)
                {
                    await capPublisher.PublishAsync("course.status.update", new UpdateCourseStatusesEvent
                    {
                        Date = today
                    });
                    _logger.LogInformation("Published course status update event");
                }

                // Ежедневно в 3:00 - предзагрузка кэша (Cache Preheating)
                if (hour == 3 && minute == 0)
                {
                    await PreheatCache(scope.ServiceProvider);
                }

                // Еженедельно в воскресенье в 2:00 - очистка старых журналов аудита
                if (now.DayOfWeek == DayOfWeek.Sunday && hour == 2 && minute == 0)
                {
                    await capPublisher.PublishAsync("audit.cleanup", new CleanupAuditLogsEvent
                    {
                        RetentionDays = 90
                    });
                    _logger.LogInformation("Published audit logs cleanup event");
                }

                // Еженедельно в воскресенье в 3:00 - очистка старых уведомлений
                if (now.DayOfWeek == DayOfWeek.Sunday && hour == 3 && minute == 0)
                {
                    await capPublisher.PublishAsync("notifications.cleanup", new CleanupNotificationsEvent
                    {
                        RetentionDays = 30
                    });
                    _logger.LogInformation("Published notifications cleanup event");
                }

                // Ежедневно в 23:00 - генерация ежедневного отчета
                if (hour == 23 && minute == 0)
                {
                    await capPublisher.PublishAsync("report.daily", new GenerateDailyReportEvent
                    {
                        Date = today
                    });
                    _logger.LogInformation("Published daily report event");
                }

                // Еженедельно в понедельник в 9:00 - проверка истекающих сертификатов
                if (now.DayOfWeek == DayOfWeek.Monday && hour == 9 && minute == 0)
                {
                    await capPublisher.PublishAsync("certificates.expiring.check", new CheckExpiringCertificatesEvent
                    {
                        WarningDays = 30
                    });
                    _logger.LogInformation("Published certificate expiration check event");
                }

                // Каждые 10 минут - обновление материализованных представлений для дашбордов
                if (minute % 10 == 0)
                {
                    await RefreshMaterializedViews(scope.ServiceProvider);
                }

                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in scheduled jobs service");
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
        }
    }

    private async Task PublishAppointmentReminders(ICapPublisher capPublisher, RehabCenterDbContext context)
    {
        var tomorrow = DateTime.Today.AddDays(1);
        var tomorrowEnd = tomorrow.AddDays(1);

        var appointments = await context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Service)
            .Where(a => a.ScheduledDateTime >= tomorrow &&
                   a.ScheduledDateTime < tomorrowEnd &&
                   a.Status == AppointmentStatus.Scheduled)
            .ToListAsync();

        _logger.LogInformation("Publishing {Count} appointment reminders", appointments.Count);

        foreach (var appointment in appointments)
        {
            await capPublisher.PublishAsync("appointment.reminder", new AppointmentReminderEvent
            {
                AppointmentId = appointment.Id,
                PatientEmail = appointment.Patient.Email ?? string.Empty,
                PatientName = appointment.Patient.FullName ?? "Пациент",
                ScheduledDateTime = appointment.ScheduledDateTime,
                ServiceName = appointment.Service.Name
            });
        }
    }

    private async Task RefreshMaterializedViews(IServiceProvider serviceProvider)
    {
        try
        {
            var hangfireJobs = serviceProvider.GetService<RehabCenter.Infrastructure.Jobs.HangfireJobs>();
            if (hangfireJobs != null)
            {
                await hangfireJobs.RefreshMaterializedViewsAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to refresh materialized views");
        }
    }

    /// <summary>
    /// Предзагрузка кэша для часто используемых данных (Cache Preheating)
    /// Запускается ежедневно в 3:00 для "разогрева" системы перед началом рабочего дня
    /// </summary>
    private async Task PreheatCache(IServiceProvider serviceProvider)
    {
        try
        {
            _logger.LogInformation("Starting cache preheating...");

            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<RehabCenterDbContext>();
            var cacheService = scope.ServiceProvider.GetRequiredService<RehabCenter.Application.Services.Interfaces.ICacheService>();

            // Предзагружаем список сотрудников
            var staffList = await context.Staff
                .Where(s => !s.IsDeleted && s.IsActive)
                .AsNoTracking()
                .ToListAsync();
            await cacheService.SetAsync("staff:list", staffList, TimeSpan.FromHours(1));
            _logger.LogInformation("Preheated staff cache: {Count} items", staffList.Count);

            // Предзагружаем список пациентов
            var patientsList = await context.Patients
                .Where(p => !p.IsDeleted)
                .AsNoTracking()
                .ToListAsync();
            await cacheService.SetAsync("patients:list", patientsList, TimeSpan.FromHours(1));
            _logger.LogInformation("Preheated patients cache: {Count} items", patientsList.Count);

            // Предзагружаем назначения на сегодня
            var today = DateTime.Today;
            var todayAppointments = await context.Appointments
                .Where(a => !a.IsDeleted && a.ScheduledDateTime >= today && a.ScheduledDateTime < today.AddDays(1))
                .AsNoTracking()
                .ToListAsync();
            await cacheService.SetAsync("appointments:today", todayAppointments, TimeSpan.FromHours(1));
            _logger.LogInformation("Preheated today's appointments cache: {Count} items", todayAppointments.Count);

            // Предзагружаем базовую статистику дашборда
            var stats = new
            {
                totalPatients = await context.Patients.CountAsync(p => !p.IsDeleted),
                totalStaff = await context.Staff.CountAsync(s => !s.IsDeleted && s.IsActive),
                appointmentsToday = todayAppointments.Count,
                activeCourses = await context.RehabilitationCourses.CountAsync(c => !c.IsDeleted && c.Status == CourseStatus.Active)
            };
            await cacheService.SetAsync("dashboard:stats", stats, TimeSpan.FromHours(1));
            _logger.LogInformation("Preheated dashboard stats cache");

            _logger.LogInformation("Cache preheating completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to preheat cache");
        }
    }
}


