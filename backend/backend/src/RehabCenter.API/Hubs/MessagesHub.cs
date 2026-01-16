using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace RehabCenter.API.Hubs;

[Authorize]
public class MessagesHub : Hub
{
    private readonly ILogger<MessagesHub> _logger;

    public MessagesHub(ILogger<MessagesHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        try
        {
            var userId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(userId))
            {
                _logger.LogWarning("MessagesHub: Connection attempt without valid user identifier");
                // Не используем Context.Abort() - это вызывает ошибку на клиенте
                // Вместо этого просто возвращаемся, соединение будет закрыто автоматически
                return;
            }

            // Добавляем пользователя в группу для уведомлений
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");

            // Добавляем пользователя в группы по ролям (для массовых рассылок)
            var roles = Context.User?.FindAll(ClaimTypes.Role).Select(c => c.Value);
            if (roles != null)
            {
                foreach (var role in roles)
                {
                    await Groups.AddToGroupAsync(Context.ConnectionId, $"role_{role}");
                }
            }

            _logger.LogInformation("MessagesHub: User {UserId} connected", userId);
            await base.OnConnectedAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MessagesHub: Error in OnConnectedAsync");
            // Не пробрасываем исключение, чтобы не вызвать ошибку закрытия соединения
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        try
        {
            var userId = Context.UserIdentifier;
            if (!string.IsNullOrEmpty(userId))
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{userId}");
            }

            var roles = Context.User?.FindAll(ClaimTypes.Role).Select(c => c.Value);
            if (roles != null)
            {
                foreach (var role in roles)
                {
                    await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"role_{role}");
                }
            }

            if (exception != null)
            {
                _logger.LogWarning(exception, "MessagesHub: User {UserId} disconnected with exception", userId);
            }
            else
            {
                _logger.LogInformation("MessagesHub: User {UserId} disconnected", userId);
            }

            await base.OnDisconnectedAsync(exception);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MessagesHub: Error in OnDisconnectedAsync");
            // Вызываем base даже при ошибке, чтобы не блокировать закрытие соединения
            try
            {
                await base.OnDisconnectedAsync(exception);
            }
            catch
            {
                // Игнорируем ошибки при вызове base
            }
        }
    }

    /// <summary>
    /// Присоединиться к группе беседы
    /// </summary>
    public async Task JoinConversation(string conversationId)
    {
        try
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"conversation_{conversationId}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MessagesHub: Error joining conversation {ConversationId}", conversationId);
            throw;
        }
    }

    /// <summary>
    /// Покинуть группу беседы
    /// </summary>
    public async Task LeaveConversation(string conversationId)
    {
        try
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"conversation_{conversationId}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MessagesHub: Error leaving conversation {ConversationId}", conversationId);
            throw;
        }
    }

    /// <summary>
    /// Уведомить о начале печати (оптимизировано: минимальный размер сообщения)
    /// </summary>
    public async Task StartTyping(string conversationId)
    {
        try
        {
            var userId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(userId))
                return;

            // Оптимизация: отправляем компактное сообщение только с необходимыми данными
            await Clients.GroupExcept($"conversation_{conversationId}", Context.ConnectionId)
                .SendAsync("UserTyping", new
                {
                    c = conversationId, // Сокращенные имена для уменьшения размера
                    u = userId,
                    t = true
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MessagesHub: Error in StartTyping for conversation {ConversationId}", conversationId);
        }
    }

    /// <summary>
    /// Уведомить об остановке печати (оптимизировано: минимальный размер сообщения)
    /// </summary>
    public async Task StopTyping(string conversationId)
    {
        try
        {
            var userId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(userId))
                return;

            // Оптимизация: отправляем компактное сообщение только с необходимыми данными
            await Clients.GroupExcept($"conversation_{conversationId}", Context.ConnectionId)
                .SendAsync("UserTyping", new
                {
                    c = conversationId, // Сокращенные имена для уменьшения размера
                    u = userId,
                    t = false
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MessagesHub: Error in StopTyping for conversation {ConversationId}", conversationId);
        }
    }

    /// <summary>
    /// Уведомить о прочтении сообщения
    /// </summary>
    public async Task MarkMessageAsRead(string conversationId, string messageId)
    {
        try
        {
            var userId = Context.UserIdentifier;
            if (string.IsNullOrEmpty(userId))
                return;

            await Clients.Group($"conversation_{conversationId}")
                .SendAsync("MessageRead", new
                {
                    ConversationId = conversationId,
                    MessageId = messageId,
                    UserId = userId,
                    ReadAt = DateTime.UtcNow
                });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MessagesHub: Error in MarkMessageAsRead");
        }
    }

    /// <summary>
    /// Получить онлайн статус пользователей в беседе
    /// </summary>
    public async Task GetOnlineUsers(string conversationId)
    {
        try
        {
            // Эта функциональность требует хранения активных соединений
            // Можно реализовать через внешний сервис или кэш
            _logger.LogInformation("GetOnlineUsers called for conversation {ConversationId}", conversationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "MessagesHub: Error in GetOnlineUsers");
        }
    }
}




