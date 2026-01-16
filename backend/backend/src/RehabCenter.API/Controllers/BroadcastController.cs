using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.API.Hubs;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/broadcast")]
[Authorize(Policy = "AdminOrManager")] // Только администраторы и руководство
public class BroadcastController : ControllerBase
{
    private readonly IBroadcastService _broadcastService;
    private readonly IHubContext<MessagesHub> _hubContext;

    public BroadcastController(IBroadcastService broadcastService, IHubContext<MessagesHub> hubContext)
    {
        _broadcastService = broadcastService;
        _hubContext = hubContext;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException("Пользователь не авторизован");
        return userId;
    }

    /// <summary>
    /// Массовая рассылка всем пользователям
    /// </summary>
    [HttpPost("all")]
    public async Task<IActionResult> BroadcastToAll([FromBody] BroadcastDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var conversation = await _broadcastService.BroadcastToAllUsersAsync(userId, dto.Subject, dto.Message);

            // Уведомляем всех пользователей через SignalR
            await _hubContext.Clients.All.SendAsync("BroadcastMessage", new
            {
                ConversationId = conversation.Id,
                Subject = dto.Subject,
                Message = dto.Message,
                SentAt = DateTime.UtcNow
            });

            return Ok(new
            {
                ConversationId = conversation.Id,
                message = "Рассылка отправлена всем пользователям"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при массовой рассылке", error = ex.Message });
        }
    }

    /// <summary>
    /// Массовая рассылка пользователям определенной роли
    /// </summary>
    [HttpPost("role/{role}")]
    public async Task<IActionResult> BroadcastToRole(string role, [FromBody] BroadcastDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var conversation = await _broadcastService.BroadcastToRoleAsync(userId, role, dto.Subject, dto.Message);

            // Уведомляем пользователей с указанной ролью через SignalR
            await _hubContext.Clients.Group($"role_{role}").SendAsync("BroadcastMessage", new
            {
                ConversationId = conversation.Id,
                Subject = dto.Subject,
                Message = dto.Message,
                SentAt = DateTime.UtcNow
            });

            return Ok(new
            {
                ConversationId = conversation.Id,
                message = $"Рассылка отправлена роли: {role}"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при рассылке роли", error = ex.Message });
        }
    }

    /// <summary>
    /// Массовая рассылка выбранным пользователям
    /// </summary>
    [HttpPost("users")]
    public async Task<IActionResult> BroadcastToUsers([FromBody] BroadcastToUsersDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var conversation = await _broadcastService.BroadcastToUsersAsync(userId, dto.UserIds, dto.Subject, dto.Message);

            // Уведомляем выбранных пользователей через SignalR
            foreach (var targetUserId in dto.UserIds)
            {
                await _hubContext.Clients.User(targetUserId.ToString()).SendAsync("BroadcastMessage", new
                {
                    ConversationId = conversation.Id,
                    Subject = dto.Subject,
                    Message = dto.Message,
                    SentAt = DateTime.UtcNow
                });
            }

            return Ok(new
            {
                ConversationId = conversation.Id,
                message = $"Рассылка отправлена {dto.UserIds.Count} пользователям"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при рассылке пользователям", error = ex.Message });
        }
    }
}

public class BroadcastDto
{
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class BroadcastToUsersDto
{
    public List<Guid> UserIds { get; set; } = new();
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}





