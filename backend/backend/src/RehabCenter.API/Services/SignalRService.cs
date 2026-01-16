using Microsoft.AspNetCore.SignalR;
using RehabCenter.API.Hubs;

namespace RehabCenter.API.Services;

public class SignalRService : ISignalRService
{
    private readonly IHubContext<ScheduleHub> _scheduleHub;
    private readonly IHubContext<NotificationHub> _notificationHub;
    private readonly IHubContext<StaffStatusHub> _staffStatusHub;
    private readonly ILogger<SignalRService> _logger;

    public SignalRService(
        IHubContext<ScheduleHub> scheduleHub,
        IHubContext<NotificationHub> notificationHub,
        IHubContext<StaffStatusHub> staffStatusHub,
        ILogger<SignalRService> logger)
    {
        _scheduleHub = scheduleHub;
        _notificationHub = notificationHub;
        _staffStatusHub = staffStatusHub;
        _logger = logger;
    }

    public async Task ScheduleUpdatedAsync(DateTime date)
    {
        try
        {
            await _scheduleHub.Clients.Group($"schedule-{date:yyyy-MM-dd}").SendAsync("ScheduleUpdated", new
            {
                date = date,
                timestamp = DateTime.UtcNow
            });
            await _scheduleHub.Clients.Group("schedule-all").SendAsync("ScheduleUpdated", new
            {
                date = date,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending schedule update");
        }
    }

    public async Task ScheduleUpdatedAsync(string staffId, DateTime date)
    {
        try
        {
            await _scheduleHub.Clients.Group($"staff-schedule-{staffId}").SendAsync("ScheduleUpdated", new
            {
                staffId = staffId,
                date = date,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending staff schedule update");
        }
    }

    public async Task ScheduleUpdatedAsync(string patientId)
    {
        try
        {
            await _scheduleHub.Clients.Group($"patient-schedule-{patientId}").SendAsync("ScheduleUpdated", new
            {
                patientId = patientId,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending patient schedule update");
        }
    }

    public async Task ConflictDetectedAsync(string staffId, string resourceId, DateTime dateTime, string conflictType)
    {
        try
        {
            await _scheduleHub.Clients.Group("schedule-conflicts").SendAsync("ConflictDetected", new
            {
                staffId = staffId,
                resourceId = resourceId,
                dateTime = dateTime,
                conflictType = conflictType, // "staff_busy", "resource_unavailable", "double_booking"
                timestamp = DateTime.UtcNow
            });

            // Также отправляем уведомление конкретному сотруднику
            await _notificationHub.Clients.Group($"user-{staffId}").SendAsync("ReceiveNotification", new
            {
                type = "warning",
                title = "Конфликт в расписании",
                message = $"Обнаружен конфликт {conflictType} на {dateTime:dd.MM.yyyy HH:mm}",
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending conflict notification");
        }
    }

    public async Task AppointmentCreatedAsync(string appointmentId)
    {
        try
        {
            await _scheduleHub.Clients.Group("schedule-all").SendAsync("AppointmentCreated", new
            {
                appointmentId = appointmentId,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending appointment created notification");
        }
    }

    public async Task AppointmentUpdatedAsync(string appointmentId)
    {
        await AppointmentUpdatedAsync(appointmentId, new Dictionary<string, object>());
    }

    public async Task AppointmentUpdatedAsync(string appointmentId, Dictionary<string, object> changes)
    {
        try
        {
            // Delta Sync: отправляем только изменения вместо полной инвалидации
            await _scheduleHub.Clients.Group("schedule-all").SendAsync("AppointmentUpdated", new
            {
                appointmentId = appointmentId,
                changes = changes, // Только измененные поля
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending appointment updated notification");
        }
    }

    public async Task AppointmentCancelledAsync(string appointmentId, string reason)
    {
        try
        {
            await _scheduleHub.Clients.Group("schedule-all").SendAsync("AppointmentCancelled", new
            {
                appointmentId = appointmentId,
                reason = reason,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending appointment cancelled notification");
        }
    }

    public async Task NotificationSentAsync(string userId, object notification)
    {
        try
        {
            await _notificationHub.Clients.Group($"user-{userId}").SendAsync("ReceiveNotification", notification);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending notification to user");
        }
    }

    public async Task NotificationSentToGroupAsync(string groupName, object notification)
    {
        try
        {
            await _notificationHub.Clients.Group(groupName).SendAsync("ReceiveNotification", notification);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending notification to group");
        }
    }

    public async Task StaffStatusChangedAsync(string staffId, string status)
    {
        try
        {
            await _staffStatusHub.Clients.Group("staff-online").SendAsync("StaffStatusChanged", new
            {
                staffId = staffId,
                status = status,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending staff status change");
        }
    }

    public async Task BedStatusChangedAsync(string bedId, string status)
    {
        try
        {
            await _notificationHub.Clients.Group("notifications-beds").SendAsync("ReceiveNotification", new
            {
                type = "info",
                title = "Изменение статуса койки",
                message = $"Койка {bedId} - {status}",
                bedId = bedId,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending bed status change");
        }
    }

    public async Task PatientStatusChangedAsync(string patientId, string status)
    {
        try
        {
            await _notificationHub.Clients.Group("notifications-patients").SendAsync("ReceiveNotification", new
            {
                type = "info",
                title = "Изменение статуса пациента",
                message = $"Пациент {patientId} - {status}",
                patientId = patientId,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending patient status change");
        }
    }

    public async Task BrigadeLocationUpdatedAsync(string brigadeId, double latitude, double longitude, string? status = null)
    {
        try
        {
            await _staffStatusHub.Clients.Group("brigades-tracking").SendAsync("BrigadeLocationUpdated", new
            {
                brigadeId = brigadeId,
                latitude = latitude,
                longitude = longitude,
                status = status,
                timestamp = DateTime.UtcNow
            });
            
            // Также отправляем в группу конкретной бригады
            await _staffStatusHub.Clients.Group($"brigade-{brigadeId}").SendAsync("BrigadeLocationUpdated", new
            {
                brigadeId = brigadeId,
                latitude = latitude,
                longitude = longitude,
                status = status,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending brigade location update");
        }
    }

    public async Task VisitStatusChangedAsync(string visitId, string status)
    {
        try
        {
            await _notificationHub.Clients.Group("notifications-mobile-rehab").SendAsync("ReceiveNotification", new
            {
                type = "info",
                title = "Изменение статуса визита",
                message = $"Визит {visitId} - {status}",
                visitId = visitId,
                status = status,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending visit status change");
        }
    }

    public async Task RouteOptimizedAsync(string brigadeId, string optimizationId)
    {
        try
        {
            await _notificationHub.Clients.Group($"brigade-{brigadeId}").SendAsync("RouteOptimized", new
            {
                brigadeId = brigadeId,
                optimizationId = optimizationId,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending route optimization notification");
        }
    }

    // Social Monitoring notifications
    public async Task CallRecordCreatedAsync(string callRecordId, string callNumber)
    {
        try
        {
            await _notificationHub.Clients.Group("notifications-social-monitoring").SendAsync("ReceiveNotification", new
            {
                type = "info",
                title = "Новое обращение",
                message = $"Зарегистрирован новый звонок: {callNumber}",
                callRecordId = callRecordId,
                callNumber = callNumber,
                timestamp = DateTime.UtcNow
            });
            
            await _notificationHub.Clients.Group("notifications-all").SendAsync("CallRecordCreated", new
            {
                callRecordId = callRecordId,
                callNumber = callNumber,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending call record created notification");
        }
    }

    public async Task CallRecordUpdatedAsync(string callRecordId)
    {
        try
        {
            await _notificationHub.Clients.Group("notifications-social-monitoring").SendAsync("CallRecordUpdated", new
            {
                callRecordId = callRecordId,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending call record updated notification");
        }
    }

    public async Task CallRecordStatusChangedAsync(string callRecordId, string status)
    {
        try
        {
            await _notificationHub.Clients.Group("notifications-social-monitoring").SendAsync("ReceiveNotification", new
            {
                type = "info",
                title = "Изменение статуса обращения",
                message = $"Статус обращения {callRecordId} изменён на: {status}",
                callRecordId = callRecordId,
                status = status,
                timestamp = DateTime.UtcNow
            });
            
            await _notificationHub.Clients.Group("notifications-all").SendAsync("CallRecordStatusChanged", new
            {
                callRecordId = callRecordId,
                status = status,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending call record status changed notification");
        }
    }

    public async Task CommitteeAppointmentScheduledAsync(string appointmentId, string committeeType, DateTime scheduledDateTime)
    {
        try
        {
            await _notificationHub.Clients.Group("notifications-social-monitoring").SendAsync("ReceiveNotification", new
            {
                type = "info",
                title = "Запись на комиссию",
                message = $"Назначена запись на {committeeType} на {scheduledDateTime:dd.MM.yyyy HH:mm}",
                appointmentId = appointmentId,
                committeeType = committeeType,
                scheduledDateTime = scheduledDateTime,
                timestamp = DateTime.UtcNow
            });
            
            await _scheduleHub.Clients.Group("schedule-all").SendAsync("CommitteeAppointmentScheduled", new
            {
                appointmentId = appointmentId,
                committeeType = committeeType,
                scheduledDateTime = scheduledDateTime,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending committee appointment scheduled notification");
        }
    }

    public async Task CommitteeAppointmentCompletedAsync(string appointmentId, bool isPassed)
    {
        try
        {
            await _notificationHub.Clients.Group("notifications-social-monitoring").SendAsync("ReceiveNotification", new
            {
                type = isPassed ? "success" : "warning",
                title = "Комиссия завершена",
                message = $"Комиссия {appointmentId} завершена. Результат: {(isPassed ? "Пройдена" : "Отклонена")}",
                appointmentId = appointmentId,
                isPassed = isPassed,
                timestamp = DateTime.UtcNow
            });
            
            await _scheduleHub.Clients.Group("schedule-all").SendAsync("CommitteeAppointmentCompleted", new
            {
                appointmentId = appointmentId,
                isPassed = isPassed,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending committee appointment completed notification");
        }
    }

    public async Task WaitingListEntryAddedAsync(string entryId)
    {
        try
        {
            await _notificationHub.Clients.Group("notifications-social-monitoring").SendAsync("ReceiveNotification", new
            {
                type = "warning",
                title = "Добавлено в лист ожидания",
                message = $"Добавлена новая запись в лист ожидания: {entryId}",
                entryId = entryId,
                timestamp = DateTime.UtcNow
            });
            
            await _notificationHub.Clients.Group("notifications-all").SendAsync("WaitingListEntryAdded", new
            {
                entryId = entryId,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending waiting list entry added notification");
        }
    }

    public async Task WaitingListEntryAssignedAsync(string entryId, string appointmentId)
    {
        try
        {
            await _notificationHub.Clients.Group("notifications-social-monitoring").SendAsync("ReceiveNotification", new
            {
                type = "success",
                title = "Назначена запись из листа ожидания",
                message = $"Запись {entryId} из листа ожидания назначена на комиссию {appointmentId}",
                entryId = entryId,
                appointmentId = appointmentId,
                timestamp = DateTime.UtcNow
            });
            
            await _notificationHub.Clients.Group("notifications-all").SendAsync("WaitingListEntryAssigned", new
            {
                entryId = entryId,
                appointmentId = appointmentId,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending waiting list entry assigned notification");
        }
    }

    public async Task BlacklistEntryAddedAsync(string blacklistId, string reason)
    {
        try
        {
            await _notificationHub.Clients.Group("notifications-social-monitoring").SendAsync("ReceiveNotification", new
            {
                type = "error",
                title = "Добавлено в чёрный список",
                message = $"Добавлена запись в чёрный список. Причина: {reason}",
                blacklistId = blacklistId,
                reason = reason,
                timestamp = DateTime.UtcNow
            });
            
            await _notificationHub.Clients.Group("notifications-all").SendAsync("BlacklistEntryAdded", new
            {
                blacklistId = blacklistId,
                reason = reason,
                timestamp = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending blacklist entry added notification");
        }
    }
}


