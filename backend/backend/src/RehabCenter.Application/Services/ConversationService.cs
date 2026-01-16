using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

public class ConversationService : IConversationService
{
    private readonly RehabCenterDbContext _context;

    public ConversationService(RehabCenterDbContext context)
    {
        _context = context;
    }

    public async Task<Conversation> CreatePrivateConversationAsync(Guid userId1, Guid userId2)
    {
        // Проверяем, существует ли уже приватная беседа между этими пользователями
        var existingConversation = await _context.Conversations
            .Include(c => c.Participants)
            .Where(c => c.Type == ConversationType.Private && !c.IsDeleted)
            .Where(c => c.Participants.Any(p => p.UserId == userId1 && p.IsActive && !p.IsDeleted))
            .Where(c => c.Participants.Any(p => p.UserId == userId2 && p.IsActive && !p.IsDeleted))
            .Where(c => c.Participants.Count(p => p.IsActive && !p.IsDeleted) == 2)
            .FirstOrDefaultAsync();

        if (existingConversation != null)
            return existingConversation;

        // Создаем новую приватную беседу
        var conversation = new Conversation
        {
            Type = ConversationType.Private,
            CreatedById = userId1,
            CreatedAt = DateTime.UtcNow,
        };

        // Генерируем имя для приватной беседы (будет показываться имя собеседника на фронтенде)
        var user1 = await _context.Users.FindAsync(userId1);
        var user2 = await _context.Users.FindAsync(userId2);
        conversation.Name = $"{user1?.FirstName} {user1?.LastName} - {user2?.FirstName} {user2?.LastName}";

        _context.Conversations.Add(conversation);
        await _context.SaveChangesAsync();

        // Добавляем участников
        var participant1 = new ConversationParticipant
        {
            ConversationId = conversation.Id,
            UserId = userId1,
            Role = ParticipantRole.Member,
            JoinedAt = DateTime.UtcNow,
            IsActive = true,
        };

        var participant2 = new ConversationParticipant
        {
            ConversationId = conversation.Id,
            UserId = userId2,
            Role = ParticipantRole.Member,
            JoinedAt = DateTime.UtcNow,
            IsActive = true,
        };

        _context.ConversationParticipants.AddRange(participant1, participant2);
        await _context.SaveChangesAsync();

        return conversation;
    }

    public async Task<Conversation> CreateGroupConversationAsync(Guid creatorId, string name, string? description, List<Guid> participantIds)
    {
        var conversation = new Conversation
        {
            Type = ConversationType.Group,
            Name = name,
            Description = description,
            CreatedById = creatorId,
            CreatedAt = DateTime.UtcNow,
        };

        _context.Conversations.Add(conversation);
        await _context.SaveChangesAsync();

        // Добавляем создателя как администратора
        var creator = new ConversationParticipant
        {
            ConversationId = conversation.Id,
            UserId = creatorId,
            Role = ParticipantRole.Admin,
            JoinedAt = DateTime.UtcNow,
            IsActive = true,
        };
        _context.ConversationParticipants.Add(creator);

        // Добавляем участников
        var participants = participantIds.Select(userId => new ConversationParticipant
        {
            ConversationId = conversation.Id,
            UserId = userId,
            Role = ParticipantRole.Member,
            JoinedAt = DateTime.UtcNow,
            IsActive = true,
        }).ToList();

        _context.ConversationParticipants.AddRange(participants);
        await _context.SaveChangesAsync();

        return conversation;
    }

    public async Task<Conversation?> GetConversationByIdAsync(Guid conversationId, Guid userId)
    {
        // Проверяем, что пользователь является участником беседы
        var isParticipant = await _context.ConversationParticipants
            .AnyAsync(cp => cp.ConversationId == conversationId && cp.UserId == userId && cp.IsActive && !cp.IsDeleted);

        if (!isParticipant)
            return null;

        return await _context.Conversations
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
            .Include(c => c.CreatedBy)
            .FirstOrDefaultAsync(c => c.Id == conversationId && !c.IsDeleted);
    }

    public async Task<List<Conversation>> GetUserConversationsAsync(Guid userId)
    {
        return await _context.Conversations
            .Include(c => c.Participants)
                .ThenInclude(p => p.User)
            .Include(c => c.CreatedBy)
            .Where(c => c.Participants.Any(p => p.UserId == userId && p.IsActive && !p.IsDeleted))
            .Where(c => !c.IsDeleted)
            .OrderByDescending(c => c.LastMessageAt ?? c.CreatedAt)
            .ToListAsync();
    }

    public async Task<Conversation> AddParticipantsToGroupAsync(Guid conversationId, Guid currentUserId, List<Guid> userIds)
    {
        var conversation = await _context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == conversationId && !c.IsDeleted);

        if (conversation == null)
            throw new Exception("Беседа не найдена");

        if (conversation.Type != ConversationType.Group)
            throw new Exception("Можно добавлять участников только в групповые беседы");

        // Проверяем права (только админы группы могут добавлять участников)
        var currentParticipant = conversation.Participants.FirstOrDefault(p => p.UserId == currentUserId && p.IsActive);
        if (currentParticipant == null || currentParticipant.Role != ParticipantRole.Admin)
            throw new UnauthorizedAccessException("Только администраторы группы могут добавлять участников");

        // Добавляем новых участников (если их еще нет)
        var existingUserIds = conversation.Participants
            .Where(p => p.IsActive && !p.IsDeleted)
            .Select(p => p.UserId)
            .ToList();

        var newParticipants = userIds
            .Where(id => !existingUserIds.Contains(id))
            .Select(userId => new ConversationParticipant
            {
                ConversationId = conversationId,
                UserId = userId,
                Role = ParticipantRole.Member,
                JoinedAt = DateTime.UtcNow,
                IsActive = true,
            })
            .ToList();

        if (newParticipants.Any())
        {
            // Используем транзакцию с IsolationLevel.ReadCommitted для атомарности операций (participants + conversation update)
            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
            try
            {
                conversation.UpdatedAt = DateTime.UtcNow; // Обновляем время последнего изменения беседы
                _context.ConversationParticipants.AddRange(newParticipants);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        return conversation;
    }

    public async Task RemoveParticipantFromGroupAsync(Guid conversationId, Guid userId, Guid currentUserId)
    {
        var conversation = await _context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == conversationId && !c.IsDeleted);

        if (conversation == null)
            throw new Exception("Беседа не найдена");

        if (conversation.Type != ConversationType.Group)
            throw new Exception("Можно удалять участников только из групповых бесед");

        // Проверяем права (админ группы или сам пользователь)
        var currentParticipant = conversation.Participants.FirstOrDefault(p => p.UserId == currentUserId && p.IsActive);
        var participantToRemove = conversation.Participants.FirstOrDefault(p => p.UserId == userId && p.IsActive);

        if (participantToRemove == null)
            return; // Участник уже удален

        if (currentParticipant?.Role != ParticipantRole.Admin && currentUserId != userId)
            throw new UnauthorizedAccessException("Недостаточно прав для удаления участника");

        // Помечаем участника как неактивного
        participantToRemove.IsActive = false;
        participantToRemove.LeftAt = DateTime.UtcNow;
        participantToRemove.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    public async Task UpdateConversationAsync(Guid conversationId, Guid userId, string? name, string? description)
    {
        var conversation = await _context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == conversationId && !c.IsDeleted);

        if (conversation == null)
            throw new Exception("Беседа не найдена");

        // Проверяем права (только админы группы могут редактировать)
        if (conversation.Type == ConversationType.Group)
        {
            var participant = conversation.Participants.FirstOrDefault(p => p.UserId == userId && p.IsActive);
            if (participant?.Role != ParticipantRole.Admin && conversation.CreatedById != userId)
                throw new UnauthorizedAccessException("Только администраторы группы могут редактировать беседу");
        }
        else if (conversation.CreatedById != userId)
        {
            throw new UnauthorizedAccessException("Только создатель беседы может ее редактировать");
        }

        if (!string.IsNullOrEmpty(name))
            conversation.Name = name;
        if (description != null)
            conversation.Description = description;

        conversation.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    public async Task DeleteConversationAsync(Guid conversationId, Guid userId)
    {
        var conversation = await _context.Conversations
            .Include(c => c.Participants)
            .FirstOrDefaultAsync(c => c.Id == conversationId && !c.IsDeleted);

        if (conversation == null)
            throw new Exception("Беседа не найдена");

        // Проверяем права
        if (conversation.Type == ConversationType.Group)
        {
            var participant = conversation.Participants.FirstOrDefault(p => p.UserId == userId && p.IsActive);
            if (participant?.Role != ParticipantRole.Admin && conversation.CreatedById != userId)
                throw new UnauthorizedAccessException("Только администраторы группы могут удалять беседу");
        }
        else if (conversation.CreatedById != userId)
        {
            throw new UnauthorizedAccessException("Только создатель беседы может ее удалить");
        }

        conversation.IsDeleted = true;
        conversation.DeletedAt = DateTime.UtcNow;
        conversation.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }

    public async Task<Conversation?> GetOrCreatePrivateConversationAsync(Guid userId1, Guid userId2)
    {
        var existing = await CreatePrivateConversationAsync(userId1, userId2);
        return existing;
    }

    public async Task MarkConversationAsReadAsync(Guid conversationId, Guid userId)
    {
        var participant = await _context.ConversationParticipants
            .FirstOrDefaultAsync(cp => cp.ConversationId == conversationId && cp.UserId == userId && cp.IsActive && !cp.IsDeleted);

        if (participant == null)
            return;

        participant.LastReadAt = DateTime.UtcNow;
        participant.UnreadCount = 0;
        participant.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
    }
}


