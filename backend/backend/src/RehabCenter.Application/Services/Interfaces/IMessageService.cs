using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;

namespace RehabCenter.Application.Services.Interfaces;

public interface IMessageService
{
    Task<Message> SendMessageAsync(Guid conversationId, Guid senderId, string content, MessageType type = MessageType.Text, string? fileUrl = null, string? fileName = null, long? fileSize = null, string? mimeType = null, Guid? replyToMessageId = null);
    Task<List<Message>> GetMessagesAsync(Guid conversationId, Guid userId, int skip = 0, int take = 50);
    Task<Message?> GetMessageByIdAsync(Guid messageId);
    Task<Message> EditMessageAsync(Guid messageId, Guid userId, string newContent);
    Task DeleteMessageAsync(Guid messageId, Guid userId);
    Task MarkMessageAsReadAsync(Guid messageId, Guid userId);
    Task<int> GetUnreadCountAsync(Guid conversationId, Guid userId);
}





