using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

public interface IBroadcastService
{
    Task<Conversation> BroadcastToAllUsersAsync(Guid senderId, string subject, string message);
    Task<Conversation> BroadcastToRoleAsync(Guid senderId, string role, string subject, string message);
    Task<Conversation> BroadcastToUsersAsync(Guid senderId, List<Guid> userIds, string subject, string message);
}





