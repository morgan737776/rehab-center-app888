using Microsoft.AspNetCore.SignalR;

namespace RehabCenter.API.Hubs;

/// <summary>
/// Hub для real-time уведомлений
/// </summary>
public class NotificationHub : Hub
{
    public async Task SubscribeToNotifications()
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user-{userId}");
            await Groups.AddToGroupAsync(Context.ConnectionId, "notifications-all");
        }
    }

    public async Task UnsubscribeFromNotifications()
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user-{userId}");
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, "notifications-all");
        }
    }

    public async Task MarkAsRead(string notificationId)
    {
        // Notification marked as read on client side
        // Server can track this if needed
        await Task.CompletedTask;
    }

    public async Task SubscribeToNotificationTypes(List<string> types)
    {
        foreach (var type in types)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"notifications-{type}");
        }
    }
}


