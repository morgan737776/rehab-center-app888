using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

public class BroadcastService : IBroadcastService
{
    private readonly RehabCenterDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMessageService _messageService;
    private readonly IConversationService _conversationService;

    public BroadcastService(
        RehabCenterDbContext context,
        UserManager<ApplicationUser> userManager,
        IMessageService messageService,
        IConversationService conversationService)
    {
        _context = context;
        _userManager = userManager;
        _messageService = messageService;
        _conversationService = conversationService;
    }

    public async Task<Conversation> BroadcastToAllUsersAsync(Guid senderId, string subject, string message)
    {
        // Получаем всех активных пользователей
        var allUsers = await _userManager.Users
            .Where(u => u.IsActive)
            .Select(u => u.Id)
            .ToListAsync();

        return await CreateBroadcastConversationAsync(senderId, subject, message, allUsers);
    }

    public async Task<Conversation> BroadcastToRoleAsync(Guid senderId, string role, string subject, string message)
    {
        // Получаем всех пользователей с указанной ролью
        var usersInRole = await _userManager.GetUsersInRoleAsync(role);
        var userIds = usersInRole
            .Where(u => u.IsActive)
            .Select(u => u.Id)
            .ToList();

        return await CreateBroadcastConversationAsync(senderId, subject, message, userIds);
    }

    public async Task<Conversation> BroadcastToUsersAsync(Guid senderId, List<Guid> userIds, string subject, string message)
    {
        return await CreateBroadcastConversationAsync(senderId, subject, message, userIds);
    }

    private async Task<Conversation> CreateBroadcastConversationAsync(Guid senderId, string subject, string message, List<Guid> userIds)
    {
        if (!userIds.Any())
            throw new Exception("Нет пользователей для рассылки");

        // Создаем групповую беседу для массовой рассылки
        var conversation = new Conversation
        {
            Type = ConversationType.Group,
            Name = subject,
            Description = "Массовая рассылка от администрации",
            CreatedById = senderId,
            CreatedAt = DateTime.UtcNow,
            IsBroadcast = true,
        };

        _context.Conversations.Add(conversation);
        await _context.SaveChangesAsync();

        // Добавляем отправителя как администратора
        var senderParticipant = new ConversationParticipant
        {
            ConversationId = conversation.Id,
            UserId = senderId,
            Role = ParticipantRole.Admin,
            JoinedAt = DateTime.UtcNow,
            IsActive = true,
        };
        _context.ConversationParticipants.Add(senderParticipant);

        // Добавляем всех получателей
        var participants = userIds.Select(userId => new ConversationParticipant
        {
            ConversationId = conversation.Id,
            UserId = userId,
            Role = ParticipantRole.Member,
            JoinedAt = DateTime.UtcNow,
            IsActive = true,
        }).ToList();

        _context.ConversationParticipants.AddRange(participants);
        await _context.SaveChangesAsync();

        // Отправляем сообщение от имени администратора
        await _messageService.SendMessageAsync(
            conversation.Id,
            senderId,
            message,
            MessageType.Text);

        return conversation;
    }
}





