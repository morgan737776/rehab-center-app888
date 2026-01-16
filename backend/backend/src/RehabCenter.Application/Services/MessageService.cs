using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

public class MessageService : IMessageService
{
    private readonly RehabCenterDbContext _context;
    private readonly IConversationService _conversationService;

    public MessageService(RehabCenterDbContext context, IConversationService conversationService)
    {
        _context = context;
        _conversationService = conversationService;
    }

    public async Task<Message> SendMessageAsync(Guid conversationId, Guid senderId, string content, MessageType type = MessageType.Text, string? fileUrl = null, string? fileName = null, long? fileSize = null, string? mimeType = null, Guid? replyToMessageId = null)
    {
        // Проверяем, что отправитель является участником беседы
        var isParticipant = await _context.ConversationParticipants
            .AnyAsync(cp => cp.ConversationId == conversationId && cp.UserId == senderId && cp.IsActive && !cp.IsDeleted);

        if (!isParticipant)
            throw new UnauthorizedAccessException("Вы не являетесь участником этой беседы");

        // Проверяем replyToMessage, если указан
        if (replyToMessageId.HasValue)
        {
            var replyToMessage = await _context.Messages
                .FirstOrDefaultAsync(m => m.Id == replyToMessageId.Value && m.ConversationId == conversationId && !m.IsDeleted);
            if (replyToMessage == null)
                replyToMessageId = null; // Игнорируем неверный ID
        }

        var message = new Message
        {
            ConversationId = conversationId,
            SenderId = senderId,
            Content = content,
            Type = type,
            FileUrl = fileUrl,
            FileName = fileName,
            FileSize = fileSize,
            MimeType = mimeType,
            ReplyToMessageId = replyToMessageId,
            SentAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
        };

        // Используем execution strategy для поддержки повторных попыток при транзакциях
        // Это необходимо, так как NpgsqlRetryingExecutionStrategy не поддерживает пользовательские транзакции напрямую
        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            // Используем транзакцию с IsolationLevel.ReadCommitted для атомарности операций (сообщение + беседа + участники)
            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
            try
            {
                _context.Messages.Add(message);

                // Обновляем информацию о последнем сообщении в беседе
                var conversation = await _context.Conversations.FindAsync(conversationId);
                if (conversation != null)
                {
                    conversation.LastMessageAt = message.SentAt;
                    conversation.LastMessagePreview = content.Length > 100 ? content.Substring(0, 100) + "..." : content;
                    conversation.UpdatedAt = DateTime.UtcNow;
                }

                // Увеличиваем счетчик непрочитанных для всех участников, кроме отправителя
                var participants = await _context.ConversationParticipants
                    .Where(cp => cp.ConversationId == conversationId && cp.UserId != senderId && cp.IsActive && !cp.IsDeleted)
                    .ToListAsync();

                foreach (var participant in participants)
                {
                    participant.UnreadCount++;
                    participant.UpdatedAt = DateTime.UtcNow;
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        });

        // Загружаем связанные данные для возврата
        await _context.Entry(message)
            .Reference(m => m.Sender)
            .LoadAsync();

        if (replyToMessageId.HasValue)
        {
            await _context.Entry(message)
                .Reference(m => m.ReplyToMessage)
                .LoadAsync();
        }

        return message;
    }

    public async Task<List<Message>> GetMessagesAsync(Guid conversationId, Guid userId, int skip = 0, int take = 50)
    {
        // Проверяем, что пользователь является участником беседы
        var isParticipant = await _context.ConversationParticipants
            .AnyAsync(cp => cp.ConversationId == conversationId && cp.UserId == userId && cp.IsActive && !cp.IsDeleted);

        if (!isParticipant)
            throw new UnauthorizedAccessException("Вы не являетесь участником этой беседы");

        return await _context.Messages
            .AsNoTracking() // Оптимизация: read-only запрос
            .Include(m => m.Sender)
            .Include(m => m.ReplyToMessage)
                .ThenInclude(rm => rm != null ? rm.Sender : null!)
            .Include(m => m.ReadBy)
            .Include(m => m.Reactions.Where(r => !r.IsDeleted))
                .ThenInclude(r => r.User)
            .Where(m => m.ConversationId == conversationId && !m.IsDeleted)
            .AsSplitQuery() // Разделяем запросы для оптимизации
            .OrderByDescending(m => m.SentAt)
            .Skip(skip)
            .Take(take)
            .OrderBy(m => m.SentAt) // Возвращаем в хронологическом порядке
            .ToListAsync();
    }

    public async Task<Message?> GetMessageByIdAsync(Guid messageId)
    {
        return await _context.Messages
            .AsNoTracking() // Оптимизация: read-only запрос
            .Include(m => m.Sender)
            .Include(m => m.ReplyToMessage)
            .Include(m => m.Conversation)
            .FirstOrDefaultAsync(m => m.Id == messageId && !m.IsDeleted);
    }

    public async Task<Message> EditMessageAsync(Guid messageId, Guid userId, string newContent)
    {
        var message = await _context.Messages
            .FirstOrDefaultAsync(m => m.Id == messageId && !m.IsDeleted);

        if (message == null)
            throw new Exception("Сообщение не найдено");

        if (message.SenderId != userId)
            throw new UnauthorizedAccessException("Вы можете редактировать только свои сообщения");

        // Ограничиваем время редактирования (например, 15 минут)
        var timeSinceSent = DateTime.UtcNow - message.SentAt;
        if (timeSinceSent.TotalMinutes > 15)
            throw new Exception("Сообщение можно редактировать только в течение 15 минут после отправки");

        message.Content = newContent;
        message.IsEdited = true;
        message.EditedAt = DateTime.UtcNow;
        message.UpdatedAt = DateTime.UtcNow;

        // Обновляем превью последнего сообщения, если это было последнее сообщение
        var conversation = await _context.Conversations.FindAsync(message.ConversationId);
        if (conversation != null && conversation.LastMessageAt == message.SentAt)
        {
            conversation.LastMessagePreview = newContent.Length > 100 ? newContent.Substring(0, 100) + "..." : newContent;
            conversation.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        await _context.Entry(message).Reference(m => m.Sender).LoadAsync();
        return message;
    }

    public async Task DeleteMessageAsync(Guid messageId, Guid userId)
    {
        var message = await _context.Messages
            .FirstOrDefaultAsync(m => m.Id == messageId && !m.IsDeleted);

        if (message == null)
            return; // Уже удалено

        // Проверяем права (только отправитель может удалить свое сообщение)
        if (message.SenderId != userId)
            throw new UnauthorizedAccessException("Вы можете удалять только свои сообщения");

        // Мягкое удаление
        message.IsDeleted = true;
        message.DeletedAt = DateTime.UtcNow;
        message.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    public async Task MarkMessageAsReadAsync(Guid messageId, Guid userId)
    {
        // Проверяем, не прочитано ли уже сообщение
        var existingRead = await _context.MessageReads
            .FirstOrDefaultAsync(mr => mr.MessageId == messageId && mr.UserId == userId);

        if (existingRead != null)
            return; // Уже прочитано

        var messageRead = new MessageRead
        {
            MessageId = messageId,
            UserId = userId,
            ReadAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow,
        };

        _context.MessageReads.Add(messageRead);

        // Обновляем LastReadAt в ConversationParticipant
        var message = await _context.Messages.FindAsync(messageId);
        if (message != null)
        {
            var participant = await _context.ConversationParticipants
                .FirstOrDefaultAsync(cp => cp.ConversationId == message.ConversationId && cp.UserId == userId && cp.IsActive);

            if (participant != null)
            {
                participant.LastReadAt = DateTime.UtcNow;
                
                // Уменьшаем счетчик непрочитанных (но не ниже нуля)
                if (participant.UnreadCount > 0)
                    participant.UnreadCount--;
                
                participant.UpdatedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync();
    }

    public async Task<int> GetUnreadCountAsync(Guid conversationId, Guid userId)
    {
        var participant = await _context.ConversationParticipants
            .FirstOrDefaultAsync(cp => cp.ConversationId == conversationId && cp.UserId == userId && cp.IsActive && !cp.IsDeleted);

        return participant?.UnreadCount ?? 0;
    }
}





