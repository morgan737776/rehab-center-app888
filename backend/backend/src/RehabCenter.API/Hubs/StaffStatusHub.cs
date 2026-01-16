using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace RehabCenter.API.Hubs;

/// <summary>
/// Hub для отслеживания онлайн статусов персонала
/// </summary>
public class StaffStatusHub : Hub
{
    private readonly ILogger<StaffStatusHub> _logger;
    private static readonly Dictionary<string, string> ConnectedStaff = new();

    public StaffStatusHub(ILogger<StaffStatusHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            ConnectedStaff[userId] = Context.ConnectionId;
            await Groups.AddToGroupAsync(Context.ConnectionId, "staff-online");
            await Clients.OthersInGroup("staff-online").SendAsync("StaffStatusChanged", new
            {
                userId = userId,
                status = "online",
                timestamp = DateTime.UtcNow
            });
            _logger.LogInformation("Staff member {UserId} connected", userId);
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId) && ConnectedStaff.ContainsKey(userId))
        {
            ConnectedStaff.Remove(userId);
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, "staff-online");
            await Clients.OthersInGroup("staff-online").SendAsync("StaffStatusChanged", new
            {
                userId = userId,
                status = "offline",
                timestamp = DateTime.UtcNow
            });
            _logger.LogInformation("Staff member {UserId} disconnected", userId);
        }
        await base.OnDisconnectedAsync(exception);
    }

    public async Task UpdateStatus(string status)
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            await Clients.OthersInGroup("staff-online").SendAsync("StaffStatusChanged", new
            {
                userId = userId,
                status = status, // "available", "busy", "away", "offline"
                timestamp = DateTime.UtcNow
            });
        }
    }

    public async Task SubscribeToStaffStatuses(List<string> staffIds)
    {
        foreach (var staffId in staffIds)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"staff-{staffId}");
        }
    }

    public static bool IsStaffOnline(string userId)
    {
        return ConnectedStaff.ContainsKey(userId);
    }

    public static IEnumerable<string> GetOnlineStaff()
    {
        return ConnectedStaff.Keys;
    }
}


