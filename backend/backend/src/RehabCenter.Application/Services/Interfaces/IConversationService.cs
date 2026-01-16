using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;

namespace RehabCenter.Application.Services.Interfaces;

public interface IConversationService
{
    Task<Conversation> CreatePrivateConversationAsync(Guid userId1, Guid userId2);
    Task<Conversation> CreateGroupConversationAsync(Guid creatorId, string name, string? description, List<Guid> participantIds);
    Task<Conversation?> GetConversationByIdAsync(Guid conversationId, Guid userId);
    Task<List<Conversation>> GetUserConversationsAsync(Guid userId);
    Task<Conversation> AddParticipantsToGroupAsync(Guid conversationId, Guid currentUserId, List<Guid> userIds);
    Task RemoveParticipantFromGroupAsync(Guid conversationId, Guid userId, Guid currentUserId);
    Task UpdateConversationAsync(Guid conversationId, Guid userId, string? name, string? description);
    Task DeleteConversationAsync(Guid conversationId, Guid userId);
    Task<Conversation?> GetOrCreatePrivateConversationAsync(Guid userId1, Guid userId2);
    Task MarkConversationAsReadAsync(Guid conversationId, Guid userId);
}





