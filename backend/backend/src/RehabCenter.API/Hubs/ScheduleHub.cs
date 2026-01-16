using Microsoft.AspNetCore.SignalR;

namespace RehabCenter.API.Hubs;

/// <summary>
/// Hub для real-time обновлений расписания и конфликтов
/// </summary>
public class ScheduleHub : Hub
{
    public async Task SubscribeToSchedule(DateTime? date = null)
    {
        var groupName = date.HasValue 
            ? $"schedule-{date.Value:yyyy-MM-dd}" 
            : "schedule-all";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
    }

    public async Task UnsubscribeFromSchedule(DateTime? date = null)
    {
        var groupName = date.HasValue 
            ? $"schedule-{date.Value:yyyy-MM-dd}" 
            : "schedule-all";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
    }

    public async Task SubscribeToConflicts()
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, "schedule-conflicts");
    }

    public async Task SubscribeToStaffSchedule(string staffId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"staff-schedule-{staffId}");
    }

    public async Task SubscribeToPatientSchedule(string patientId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"patient-schedule-{patientId}");
    }

    public async Task SubscribeToResourceSchedule(string resourceId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"resource-schedule-{resourceId}");
    }
}


