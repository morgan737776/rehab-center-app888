namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для отправки real-time уведомлений через SignalR
/// </summary>
public interface ISignalRService
{
    Task ScheduleUpdatedAsync(DateTime date);
    Task ScheduleUpdatedAsync(string staffId, DateTime date);
    Task ScheduleUpdatedAsync(string patientId);
    Task ConflictDetectedAsync(string staffId, string resourceId, DateTime dateTime, string conflictType);
    Task AppointmentCreatedAsync(string appointmentId);
    Task AppointmentUpdatedAsync(string appointmentId);
    Task AppointmentUpdatedAsync(string appointmentId, Dictionary<string, object> changes); // Delta Sync
    Task AppointmentCancelledAsync(string appointmentId, string reason);
    Task NotificationSentAsync(string userId, object notification);
    Task NotificationSentToGroupAsync(string groupName, object notification);
    Task StaffStatusChangedAsync(string staffId, string status);
    Task BedStatusChangedAsync(string bedId, string status);
    Task PatientStatusChangedAsync(string patientId, string status);

    // Social Monitoring notifications
    Task CallRecordCreatedAsync(string callRecordId, string callNumber);
    Task CallRecordUpdatedAsync(string callRecordId);
    Task CallRecordStatusChangedAsync(string callRecordId, string status);
    Task CommitteeAppointmentScheduledAsync(string appointmentId, string committeeType, DateTime scheduledDateTime);
    Task CommitteeAppointmentCompletedAsync(string appointmentId, bool isPassed);
    Task WaitingListEntryAddedAsync(string entryId);
    Task WaitingListEntryAssignedAsync(string entryId, string appointmentId);
    Task BlacklistEntryAddedAsync(string blacklistId, string reason);
    
    // Мобильная реабилитация
    Task BrigadeLocationUpdatedAsync(string brigadeId, double latitude, double longitude, string? status = null);
    Task VisitStatusChangedAsync(string visitId, string status);
    Task RouteOptimizedAsync(string brigadeId, string optimizationId);
}


