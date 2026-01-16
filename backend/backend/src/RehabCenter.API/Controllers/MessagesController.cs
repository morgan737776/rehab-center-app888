using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using MediatR;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;
using System.IO.Compression;
using RehabCenter.API.Hubs;
using RehabCenter.API.Helpers;
using RehabCenter.Application.Queries;
using RehabCenter.Application.Commands;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/messages")]
[Authorize]
public class MessagesController : ControllerBase
{
    private readonly IConversationService _conversationService;
    private readonly IMessageService _messageService;
    private readonly RehabCenterDbContext _context;
    private readonly IHubContext<MessagesHub> _hubContext;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<MessagesController> _logger;
    private readonly IMediator _mediator;

    public MessagesController(
        IConversationService conversationService,
        IMessageService messageService,
        RehabCenterDbContext context,
        IHubContext<MessagesHub> hubContext,
        IWebHostEnvironment environment,
        ILogger<MessagesController> logger,
        IMediator mediator)
    {
        _conversationService = conversationService;
        _messageService = messageService;
        _context = context;
        _hubContext = hubContext;
        _environment = environment;
        _logger = logger;
        _mediator = mediator;
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException("Пользователь не авторизован");
        return userId;
    }

    #region Conversations

    /// <summary>
    /// Получить все беседы текущего пользователя
    /// </summary>
    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations()
    {
        try
        {
            var userId = GetCurrentUserId();
            var conversations = await _conversationService.GetUserConversationsAsync(userId);

            var result = conversations.Select(c => new
            {
                c.Id,
                c.Name,
                c.Type,
                c.Description,
                c.AvatarUrl,
                c.IsBroadcast,
                LastMessageAt = c.LastMessageAt,
                LastMessagePreview = c.LastMessagePreview,
                CreatedBy = new
                {
                    c.CreatedBy.Id,
                    Name = $"{c.CreatedBy.FirstName} {c.CreatedBy.LastName}",
                    c.CreatedBy.Email
                },
                Participants = c.Participants
                    .Where(p => p.IsActive && !p.IsDeleted)
                    .Select(p => new
                    {
                        p.UserId,
                        UserName = $"{p.User.FirstName} {p.User.LastName}",
                        p.User.Email,
                        p.Role,
                        p.UnreadCount,
                        p.LastReadAt
                    }),
                UnreadCount = c.Participants
                    .FirstOrDefault(p => p.UserId == userId && p.IsActive && !p.IsDeleted)?.UnreadCount ?? 0
            }).ToList();

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении бесед", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить беседу по ID
    /// </summary>
    [HttpGet("conversations/{id}")]
    public async Task<IActionResult> GetConversation(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var conversation = await _conversationService.GetConversationByIdAsync(id, userId);

            if (conversation == null)
                return NotFound(new { message = "Беседа не найдена" });

            var result = new
            {
                conversation.Id,
                conversation.Name,
                conversation.Type,
                conversation.Description,
                conversation.AvatarUrl,
                conversation.IsBroadcast,
                LastMessageAt = conversation.LastMessageAt,
                LastMessagePreview = conversation.LastMessagePreview,
                CreatedBy = new
                {
                    conversation.CreatedBy.Id,
                    Name = $"{conversation.CreatedBy.FirstName} {conversation.CreatedBy.LastName}",
                    conversation.CreatedBy.Email
                },
                Participants = conversation.Participants
                    .Where(p => p.IsActive && !p.IsDeleted)
                    .Select(p => new
                    {
                        p.UserId,
                        UserName = $"{p.User.FirstName} {p.User.LastName}",
                        p.User.Email,
                        p.Role,
                        p.UnreadCount,
                        p.LastReadAt
                    })
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении беседы", error = ex.Message });
        }
    }

    /// <summary>
    /// Создать приватную беседу
    /// </summary>
    [HttpPost("conversations/private")]
    public async Task<IActionResult> CreatePrivateConversation([FromBody] CreatePrivateConversationDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var conversation = await _conversationService.GetOrCreatePrivateConversationAsync(userId, dto.UserId);

            await _hubContext.Clients.User(userId.ToString()).SendAsync("ConversationCreated", conversation.Id);
            await _hubContext.Clients.User(dto.UserId.ToString()).SendAsync("ConversationCreated", conversation.Id);

            return Ok(new
            {
                conversation.Id,
                conversation.Name,
                conversation.Type
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при создании беседы", error = ex.Message });
        }
    }

    /// <summary>
    /// Создать групповую беседу
    /// </summary>
    [HttpPost("conversations/group")]
    public async Task<IActionResult> CreateGroupConversation([FromBody] CreateGroupConversationDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var conversation = await _conversationService.CreateGroupConversationAsync(
                userId, dto.Name, dto.Description, dto.ParticipantIds);

            // Уведомляем всех участников через SignalR
            foreach (var participantId in dto.ParticipantIds)
            {
                await _hubContext.Clients.User(participantId.ToString()).SendAsync("ConversationCreated", conversation.Id);
            }

            return Ok(new
            {
                conversation.Id,
                conversation.Name,
                conversation.Type
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при создании группы", error = ex.Message });
        }
    }

    /// <summary>
    /// Обновить беседу (название, описание)
    /// </summary>
    [HttpPut("conversations/{id}")]
    public async Task<IActionResult> UpdateConversation(Guid id, [FromBody] UpdateConversationDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _conversationService.UpdateConversationAsync(id, userId, dto.Name, dto.Description);

            await _hubContext.Clients.Group($"conversation_{id}").SendAsync("ConversationUpdated", id);

            return Ok(new { message = "Беседа обновлена" });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при обновлении беседы", error = ex.Message });
        }
    }

    /// <summary>
    /// Добавить участников в группу
    /// </summary>
    [HttpPost("conversations/{id}/participants")]
    public async Task<IActionResult> AddParticipants(Guid id, [FromBody] AddParticipantsDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _conversationService.AddParticipantsToGroupAsync(id, userId, dto.UserIds);

            // Уведомляем новых участников
            foreach (var participantId in dto.UserIds)
            {
                await _hubContext.Clients.User(participantId.ToString()).SendAsync("ConversationCreated", id);
            }

            await _hubContext.Clients.Group($"conversation_{id}").SendAsync("ParticipantsAdded", id, dto.UserIds);

            return Ok(new { message = "Участники добавлены" });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при добавлении участников", error = ex.Message });
        }
    }

    /// <summary>
    /// Удалить участника из группы
    /// </summary>
    [HttpDelete("conversations/{id}/participants/{userId}")]
    public async Task<IActionResult> RemoveParticipant(Guid id, Guid userId)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            await _conversationService.RemoveParticipantFromGroupAsync(id, userId, currentUserId);

            await _hubContext.Clients.User(userId.ToString()).SendAsync("ConversationRemoved", id);
            await _hubContext.Clients.Group($"conversation_{id}").SendAsync("ParticipantRemoved", id, userId);

            return Ok(new { message = "Участник удален" });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при удалении участника", error = ex.Message });
        }
    }

    /// <summary>
    /// Пометить беседу как прочитанную
    /// </summary>
    [HttpPost("conversations/{id}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _conversationService.MarkConversationAsReadAsync(id, userId);

            // Уведомляем через SignalR
            await _hubContext.Clients.Group($"conversation_{id}").SendAsync("ConversationRead", id, userId);

            return Ok(new { message = "Беседа помечена как прочитанная" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при пометке беседы как прочитанной");
            return StatusCode(500, new { message = "Ошибка при пометке беседы как прочитанной", error = ex.Message });
        }
    }

    // (duplicate MarkMessageAsRead removed)

    /// <summary>
    /// Старый метод (для обратной совместимости)
    /// </summary>
    [HttpPost("conversations/{id}/read-old")]
    public async Task<IActionResult> MarkAsReadOld(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _conversationService.MarkConversationAsReadAsync(id, userId);

            await _hubContext.Clients.Group($"conversation_{id}").SendAsync("ConversationRead", id, userId);

            return Ok(new { message = "Беседа помечена как прочитанная" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при отметке беседы", error = ex.Message });
        }
    }

    #endregion

    #region Messages

    /// <summary>
    /// Получить сообщения из беседы
    /// </summary>
    [HttpGet("conversations/{id}/messages")]
    public async Task<IActionResult> GetMessages(Guid id, [FromQuery] int skip = 0, [FromQuery] int take = 50)
    {
        try
        {
            var userId = GetCurrentUserId();
            var messages = await _messageService.GetMessagesAsync(id, userId, skip, take);

            var result = messages.Select(m => new
            {
                m.Id,
                m.Content,
                m.Type,
                m.FileUrl,
                m.FileName,
                m.FileSize,
                m.MimeType,
                m.SentAt,
                m.IsEdited,
                m.EditedAt,
                m.IsDeleted,
                Sender = m.Sender != null ? new
                {
                    m.Sender.Id,
                    Name = $"{m.Sender.FirstName} {m.Sender.LastName}",
                    m.Sender.Email
                } : null,
                ReplyTo = m.ReplyToMessage != null ? new
                {
                    m.ReplyToMessage.Id,
                    m.ReplyToMessage.Content,
                    SenderName = m.ReplyToMessage.Sender != null ? $"{m.ReplyToMessage.Sender.FirstName} {m.ReplyToMessage.Sender.LastName}" : "Unknown"
                } : null,
                ReadBy = m.ReadBy != null ? m.ReadBy.Select(rb => new
                {
                    rb.UserId,
                    rb.ReadAt
                }).Cast<object>().ToList() : new List<object>(),
                Reactions = m.Reactions != null ? m.Reactions
                    .Where(r => !r.IsDeleted)
                    .GroupBy(r => r.Emoji)
                    .Select(g => new
                    {
                        Emoji = g.Key,
                        Count = g.Count(),
                        UserIds = g.Select(r => r.UserId).ToList()
                    }).Cast<object>().ToList() : new List<object>()
            }).ToList();

            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении сообщений", error = ex.Message });
        }
    }

    /// <summary>
    /// Загрузить файл для сообщения
    /// </summary>
    [HttpPost("upload-file")]
    public async Task<IActionResult> UploadFile([FromForm] IFormFile file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "Файл не предоставлен" });

        // Максимальный размер файла: 50MB
        const long maxFileSize = 50 * 1024 * 1024;
        if (file.Length > maxFileSize)
            return BadRequest(new { message = "Размер файла превышает 50 МБ" });

        try
        {
            var uploadsFolder = Path.Combine(_environment.ContentRootPath, "uploads", "messages");
            if (!Directory.Exists(uploadsFolder))
                Directory.CreateDirectory(uploadsFolder);

            var fileExtension = Path.GetExtension(file.FileName);
            var fileName = $"{Guid.NewGuid()}{fileExtension}";
            var filePath = Path.Combine(uploadsFolder, fileName);

            // Оптимизация: используем буферизацию для больших файлов
            const int bufferSize = 81920; // 80KB буфер для оптимизации I/O
            using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, useAsync: true))
            {
                await file.CopyToAsync(stream, CancellationToken.None);
            }

            // Определяем тип сообщения на основе MIME типа
            var messageType = MessageType.Text;
            if (file.ContentType.StartsWith("image/"))
                messageType = MessageType.Image;
            else if (file.ContentType.StartsWith("video/") || file.ContentType.StartsWith("audio/") || !string.IsNullOrEmpty(fileExtension))
                messageType = MessageType.File;

            // Возвращаем относительный URL для фронтенда
            var fileUrl = $"/api/messages/files/{fileName}";

            return Ok(new
            {
                fileUrl,
                fileName = file.FileName,
                fileSize = file.Length,
                mimeType = file.ContentType,
                messageType = messageType.ToString()
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при загрузке файла");
            return StatusCode(500, new { message = "Ошибка при загрузке файла", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить файл по имени
    /// </summary>
    [HttpGet("files/{fileName}")]
    public async Task<IActionResult> GetFile(string fileName, [FromQuery] string? originalFileName = null)
    {
        try
        {
            // Получаем ID текущего пользователя
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
                return Unauthorized(new { message = "Не авторизован" });

            var uploadsFolder = Path.Combine(_environment.ContentRootPath, "uploads", "messages");
            var filePath = Path.Combine(uploadsFolder, fileName);

            if (!System.IO.File.Exists(filePath))
                return NotFound(new { message = "Файл не найден" });

            // Проверяем, что пользователь имеет доступ к этому файлу
            // Файл должен принадлежать сообщению в беседе, где пользователь является участником
            // Ищем сообщение по имени файла в FileUrl
            var fileUrlPattern = $"/api/messages/files/{fileName}";
            var message = await _context.Messages
                .AsNoTracking()
                .Include(m => m.Conversation)
                    .ThenInclude(c => c.Participants)
                .FirstOrDefaultAsync(m => m.FileUrl != null && (m.FileUrl == fileUrlPattern || m.FileUrl.EndsWith(fileName)) && !m.IsDeleted);

            if (message != null)
            {
                // Проверяем, что пользователь является участником беседы
                var isParticipant = message.Conversation.Participants
                    .Any(p => p.UserId == userId && p.IsActive && !p.IsDeleted);

                if (!isParticipant)
                {
                    _logger.LogWarning("Пользователь {UserId} пытается получить доступ к файлу {FileName} из беседы, участником которой не является", userId, fileName);
                    return Forbid("Вы не имеете доступа к этому файлу");
                }
                
                _logger.LogInformation("Пользователь {UserId} получил доступ к файлу {FileName} из беседы {ConversationId}", userId, fileName, message.ConversationId);
            }
            else
            {
                // Если сообщение не найдено, логируем это для отладки
                _logger.LogWarning("Сообщение с файлом {FileName} не найдено в базе данных. Разрешаем доступ к файлу.", fileName);
            }
            // Если сообщение не найдено, но файл существует, разрешаем доступ
            // (это может быть файл, загруженный до добавления проверки доступа)

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            var mimeType = "application/octet-stream";

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            if (extension == ".jpg" || extension == ".jpeg") mimeType = "image/jpeg";
            else if (extension == ".png") mimeType = "image/png";
            else if (extension == ".gif") mimeType = "image/gif";
            else if (extension == ".pdf") mimeType = "application/pdf";
            else if (extension == ".doc" || extension == ".docx") mimeType = "application/msword";
            else if (extension == ".xls" || extension == ".xlsx") mimeType = "application/vnd.ms-excel";
            else if (extension == ".zip") mimeType = "application/zip";
            else if (extension == ".mp4") mimeType = "video/mp4";
            else if (extension == ".mp3") mimeType = "audio/mpeg";

            // Используем оригинальное имя файла, если оно передано, иначе используем сохраненное имя
            var downloadFileName = !string.IsNullOrEmpty(originalFileName) ? originalFileName : fileName;

            // Для файлов (не изображений) устанавливаем Content-Disposition для принудительного скачивания
            var isFileDownload = !mimeType.StartsWith("image/") && !string.IsNullOrEmpty(originalFileName);
            
            if (isFileDownload)
            {
                Response.Headers.Add("Content-Disposition", $"attachment; filename=\"{Uri.EscapeDataString(downloadFileName)}\"");
            }

            return File(fileBytes, mimeType, downloadFileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении файла");
            return StatusCode(500, new { message = "Ошибка при получении файла", error = ex.Message });
        }
    }

    /// <summary>
    /// Отправить сообщение (с поддержкой файлов через FormData)
    /// </summary>
    [HttpPost("conversations/{id}/messages")]
    [Consumes("multipart/form-data")]
    [DisableRequestSizeLimit]
    public async Task<IActionResult> SendMessage(Guid id, [FromForm] SendMessageFormDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            
            // Обработка файла, если он есть
            string? fileUrl = null;
            string? fileName = null;
            long? fileSize = null;
            string? mimeType = null;
            MessageType messageType = MessageType.Text;

            if (dto.File != null && dto.File.Length > 0)
            {
                // Максимальный размер файла: 50MB
                const long maxFileSize = 50 * 1024 * 1024;
                if (dto.File.Length > maxFileSize)
                    return BadRequest(new { message = "Размер файла превышает 50 МБ" });

                var uploadsFolder = Path.Combine(_environment.ContentRootPath, "uploads", "messages");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var fileExtension = Path.GetExtension(dto.File.FileName);
                var savedFileName = $"{Guid.NewGuid()}{fileExtension}";
                var filePath = Path.Combine(uploadsFolder, savedFileName);

                // Создаем папку, если не существует
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                // Оптимизация: используем буферизацию для больших файлов
                const int bufferSize = 81920; // 80KB буфер для оптимизации I/O
                using (var stream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, bufferSize, useAsync: true))
                {
                    await dto.File.CopyToAsync(stream, CancellationToken.None);
                }

                // Сохраняем относительный URL для API и полный путь для надежности
                fileUrl = $"/api/messages/files/{savedFileName}";
                fileName = dto.File.FileName;
                fileSize = dto.File.Length;
                mimeType = dto.File.ContentType;

                _logger.LogInformation("Файл сохранен: {FilePath}, Размер: {FileSize} байт, MIME: {MimeType}", filePath, fileSize, mimeType);

                // Определяем тип сообщения
                if (mimeType.StartsWith("image/"))
                    messageType = MessageType.Image;
                else if (mimeType.StartsWith("video/") || mimeType.StartsWith("audio/") || !string.IsNullOrEmpty(fileExtension))
                    messageType = MessageType.File;
            }
            else if (!string.IsNullOrEmpty(dto.FileUrl))
            {
                // Файл уже загружен ранее, используем переданные данные
                fileUrl = dto.FileUrl;
                fileName = dto.FileName;
                fileSize = dto.FileSize;
                mimeType = dto.MimeType;
                
                if (!string.IsNullOrEmpty(dto.TypeStr))
                    Enum.TryParse<MessageType>(dto.TypeStr, out messageType);
            }

            // Если тип указан явно в DTO, используем его
            if (dto.Type.HasValue)
                messageType = dto.Type.Value;

            var message = await _messageService.SendMessageAsync(
                id, userId, dto.Content ?? string.Empty, messageType,
                fileUrl, fileName, fileSize, mimeType, dto.ReplyToMessageId);

            // Отправляем через SignalR всем участникам беседы
            await _hubContext.Clients.Group($"conversation_{id}").SendAsync("NewMessage", new
            {
                message.Id,
                message.Content,
                message.Type,
                message.FileUrl,
                message.FileName,
                message.FileSize,
                message.MimeType,
                message.SentAt,
                Sender = new
                {
                    message.Sender.Id,
                    Name = $"{message.Sender.FirstName} {message.Sender.LastName}",
                    Email = message.Sender.Email
                },
                ConversationId = id
            });

            // Уведомляем пользователей о новом сообщении
            var participants = await _context.ConversationParticipants
                .AsNoTracking()
                .Where(cp => cp.ConversationId == id && cp.IsActive && !cp.IsDeleted)
                .ToListAsync();

            var preview = !string.IsNullOrEmpty(message.Content) 
                ? (message.Content.Length > 50 ? message.Content.Substring(0, 50) + "..." : message.Content)
                : (message.Type == MessageType.Image ? "📷 Изображение" : message.Type == MessageType.File ? "📎 Файл" : "");

            var conversation = await _context.Conversations.FindAsync(id);
            var conversationName = conversation?.Name ?? "Беседа";

            foreach (var participant in participants)
            {
                if (participant.UserId != userId) // Не уведомляем отправителя
                {
                    await _hubContext.Clients.User(participant.UserId.ToString()).SendAsync("NewMessageNotification", new
                    {
                        ConversationId = id,
                        ConversationName = conversationName,
                        MessageId = message.Id,
                        SenderName = $"{message.Sender.FirstName} {message.Sender.LastName}",
                        Preview = preview
                    });
                }
            }

            return Ok(new
            {
                message.Id,
                message.Content,
                message.Type,
                message.FileUrl,
                message.FileName,
                message.FileSize,
                message.MimeType,
                message.SentAt,
                Sender = new
                {
                    message.Sender.Id,
                    Name = $"{message.Sender.FirstName} {message.Sender.LastName}",
                    Email = message.Sender.Email
                }
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при отправке сообщения");
            return StatusCode(500, new { message = "Ошибка при отправке сообщения", error = ex.Message });
        }
    }

    /// <summary>
    /// Редактировать сообщение
    /// </summary>
    [HttpPut("messages/{id}")]
    public async Task<IActionResult> EditMessage(Guid id, [FromBody] EditMessageDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var message = await _messageService.EditMessageAsync(id, userId, dto.Content);

            await _hubContext.Clients.Group($"conversation_{message.ConversationId}").SendAsync("MessageEdited", new
            {
                message.Id,
                message.Content,
                message.EditedAt
            });

            return Ok(new { message = "Сообщение отредактировано" });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при редактировании сообщения", error = ex.Message });
        }
    }

    /// <summary>
    /// Удалить сообщение
    /// </summary>
    [HttpDelete("messages/{id}")]
    public async Task<IActionResult> DeleteMessage(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            // Используем CQRS Query для получения сообщения
            var query = new GetMessageByIdQuery(id);
            var messageObj = await _mediator.Send(query);
            
            if (messageObj == null)
                return NotFound(new { message = "Сообщение не найдено" });

            // Получаем ConversationId из результата
            var conversationId = ((dynamic)messageObj).ConversationId;
            
            await _messageService.DeleteMessageAsync(id, userId);

            await _hubContext.Clients.Group($"conversation_{conversationId}").SendAsync("MessageDeleted", id);

            return Ok(new { message = "Сообщение удалено" });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при удалении сообщения", error = ex.Message });
        }
    }

    /// <summary>
    /// Пометить сообщение как прочитанное
    /// </summary>
    [HttpPost("messages/{id}/read")]
    public async Task<IActionResult> MarkMessageAsRead(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            await _messageService.MarkMessageAsReadAsync(id, userId);

            // Используем CQRS Query для получения сообщения
            var query = new GetMessageByIdQuery(id);
            var messageObj = await _mediator.Send(query);
            if (messageObj != null)
            {
                var conversationId = ((dynamic)messageObj).ConversationId;
                await _hubContext.Clients.Group($"conversation_{conversationId}").SendAsync("MessageRead", new
                {
                    MessageId = id,
                    UserId = userId,
                    ReadAt = DateTime.UtcNow
                });
            }

            return Ok(new { message = "Сообщение помечено как прочитанное" });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при отметке сообщения", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить количество непрочитанных сообщений
    /// </summary>
    [HttpGet("conversations/{id}/unread")]
    public async Task<IActionResult> GetUnreadCount(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var count = await _messageService.GetUnreadCountAsync(id, userId);
            return Ok(new { UnreadCount = count });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении количества непрочитанных", error = ex.Message });
        }
    }

    #region Message Reactions

    /// <summary>
    /// Добавить реакцию на сообщение
    /// </summary>
    [HttpPost("messages/{id}/reactions")]
    public async Task<IActionResult> AddReaction(Guid id, [FromBody] AddReactionDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            // Проверяем, есть ли уже такая реакция от этого пользователя
            var existingReaction = await _context.MessageReactions
                .FirstOrDefaultAsync(r => r.MessageId == id && r.UserId == userId && r.Emoji == dto.Emoji && !r.IsDeleted);
            
            var message = await _context.Messages
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);

            if (message == null)
                return NotFound(new { message = "Сообщение не найдено" });

            if (existingReaction != null)
            {
                // Реакция уже существует, удаляем её (переключение)
                existingReaction.IsDeleted = true;
                existingReaction.DeletedAt = DateTime.UtcNow;
                existingReaction.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                await _hubContext.Clients.Group($"conversation_{message.ConversationId}").SendAsync("ReactionRemoved", new
                {
                    MessageId = id,
                    UserId = userId,
                    Emoji = dto.Emoji
                });

                return Ok(new { message = "Реакция удалена", removed = true });
            }

            // Создаём новую реакцию
            var reaction = new MessageReaction
            {
                Id = Guid.NewGuid(),
                MessageId = id,
                UserId = userId,
                Emoji = dto.Emoji,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.MessageReactions.Add(reaction);
            await _context.SaveChangesAsync();

            // Отправляем уведомление через SignalR
            await _hubContext.Clients.Group($"conversation_{message.ConversationId}").SendAsync("ReactionAdded", new
            {
                MessageId = id,
                UserId = userId,
                Emoji = dto.Emoji,
                ReactionId = reaction.Id
            });

            return Ok(new { message = "Реакция добавлена", reactionId = reaction.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении реакции");
            return StatusCode(500, new { message = "Ошибка при добавлении реакции", error = ex.Message });
        }
    }

    /// <summary>
    /// Удалить реакцию на сообщение
    /// </summary>
    [HttpDelete("messages/{id}/reactions/{emoji}")]
    public async Task<IActionResult> RemoveReaction(Guid id, string emoji)
    {
        try
        {
            var userId = GetCurrentUserId();
            var reaction = await _context.MessageReactions
                .Include(r => r.Message)
                .FirstOrDefaultAsync(r => r.MessageId == id && r.UserId == userId && r.Emoji == emoji && !r.IsDeleted);

            if (reaction == null)
                return NotFound(new { message = "Реакция не найдена" });

            reaction.IsDeleted = true;
            reaction.DeletedAt = DateTime.UtcNow;
            reaction.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            await _hubContext.Clients.Group($"conversation_{reaction.Message.ConversationId}").SendAsync("ReactionRemoved", new
            {
                MessageId = id,
                UserId = userId,
                Emoji = emoji
            });

            return Ok(new { message = "Реакция удалена" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении реакции");
            return StatusCode(500, new { message = "Ошибка при удалении реакции", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить реакции на сообщение
    /// </summary>
    [HttpGet("messages/{id}/reactions")]
    public async Task<IActionResult> GetReactions(Guid id)
    {
        try
        {
            var reactions = await _context.MessageReactions
                .AsNoTracking()
                .Include(r => r.User)
                .Where(r => r.MessageId == id && !r.IsDeleted)
                .GroupBy(r => r.Emoji)
                .Select(g => new
                {
                    Emoji = g.Key,
                    Count = g.Count(),
                    UserIds = g.Select(r => r.UserId).ToList(),
                    Users = g.Select(r => new
                    {
                        r.User.Id,
                        Name = $"{r.User.FirstName} {r.User.LastName}",
                        r.User.Email
                    }).ToList()
                })
                .ToListAsync();

            return Ok(reactions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении реакций");
            return StatusCode(500, new { message = "Ошибка при получении реакций", error = ex.Message });
        }
    }

    #endregion

    /// <summary>
    /// Загрузить архив всех файлов беседы
    /// </summary>
    [HttpGet("conversations/{id}/export/files")]
    public async Task<IActionResult> ExportConversationFiles(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var isParticipant = await _context.ConversationParticipants
                .AsNoTracking()
                .AnyAsync(cp => cp.ConversationId == id && cp.UserId == userId && cp.IsActive && !cp.IsDeleted);

            if (!isParticipant)
                return Forbid("Вы не являетесь участником этой беседы");

            // Получаем все сообщения с файлами
            var messagesWithFiles = await _context.Messages
                .AsNoTracking()
                .Where(m => m.ConversationId == id && !m.IsDeleted && !string.IsNullOrEmpty(m.FileUrl))
                .ToListAsync();

            if (messagesWithFiles.Count == 0)
                return BadRequest(new { message = "В беседе нет файлов для экспорта" });

            // Создаем временную папку для архива
            var tempFolder = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempFolder);

            try
            {
                var uploadsFolder = Path.Combine(_environment.ContentRootPath, "uploads", "messages");
                var filesAdded = new List<string>();

                foreach (var message in messagesWithFiles)
                {
                    // Извлекаем имя файла из FileUrl
                    var fileNameFromUrl = message.FileUrl?.Replace("/api/messages/files/", "")?.Split('?')[0];
                    if (string.IsNullOrEmpty(fileNameFromUrl))
                        continue;

                    var sourceFilePath = Path.Combine(uploadsFolder, fileNameFromUrl);
                    if (System.IO.File.Exists(sourceFilePath))
                    {
                        // Используем оригинальное имя файла или имя из БД, если есть
                        var destinationFileName = !string.IsNullOrEmpty(message.FileName)
                            ? $"{message.SentAt:yyyyMMdd_HHmmss}_{SanitizeFileName(message.FileName)}"
                            : $"{message.SentAt:yyyyMMdd_HHmmss}_{fileNameFromUrl}";

                        var destinationFilePath = Path.Combine(tempFolder, destinationFileName);
                        System.IO.File.Copy(sourceFilePath, destinationFilePath);
                        filesAdded.Add(destinationFileName);
                    }
                }

                if (filesAdded.Count == 0)
                {
                    Directory.Delete(tempFolder, true);
                    return BadRequest(new { message = "Не удалось найти файлы на сервере" });
                }

                // Создаем ZIP архив
                var zipFileName = $"conversation_{id}_files_{DateTime.UtcNow:yyyyMMdd_HHmmss}.zip";
                var zipPath = Path.Combine(Path.GetTempPath(), zipFileName);

                System.IO.Compression.ZipFile.CreateFromDirectory(tempFolder, zipPath);

                // Читаем ZIP файл
                var zipBytes = await System.IO.File.ReadAllBytesAsync(zipPath);

                // Удаляем временные файлы
                Directory.Delete(tempFolder, true);
                System.IO.File.Delete(zipPath);

                return File(zipBytes, "application/zip", zipFileName);
            }
            catch
            {
                // Очистка в случае ошибки
                if (Directory.Exists(tempFolder))
                    Directory.Delete(tempFolder, true);
                throw;
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при экспорте файлов беседы");
            return StatusCode(500, new { message = "Ошибка при экспорте файлов", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить все сообщения беседы (для экспорта)
    /// </summary>
    [HttpGet("conversations/{id}/messages/all")]
    public async Task<IActionResult> GetAllMessages(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            
            // Проверяем участие в беседе
            var isParticipant = await _context.ConversationParticipants
                .AnyAsync(cp => cp.ConversationId == id && cp.UserId == userId && cp.IsActive && !cp.IsDeleted);

            if (!isParticipant)
                return Forbid("Вы не являетесь участником этой беседы");

            // Получаем все сообщения (без лимита)
            var messages = await _context.Messages
                .AsNoTracking()
                .Include(m => m.Sender)
                .Include(m => m.ReplyToMessage)
                    .ThenInclude(rm => rm != null ? rm.Sender : null!)
                .Where(m => m.ConversationId == id && !m.IsDeleted)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            var conversation = await _context.Conversations
                .AsNoTracking()
                .Include(c => c.Participants.Where(p => p.IsActive && !p.IsDeleted))
                    .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(c => c.Id == id);

            var result = messages.Select(m => new
            {
                m.Id,
                m.Content,
                m.Type,
                m.FileUrl,
                m.FileName,
                m.FileSize,
                m.MimeType,
                m.SentAt,
                m.IsEdited,
                m.EditedAt,
                Sender = new
                {
                    m.Sender.Id,
                    Name = $"{m.Sender.FirstName} {m.Sender.LastName}",
                    m.Sender.Email
                },
                ReplyTo = m.ReplyToMessage != null ? new
                {
                    m.ReplyToMessage.Id,
                    m.ReplyToMessage.Content,
                    SenderName = $"{m.ReplyToMessage.Sender.FirstName} {m.ReplyToMessage.Sender.LastName}"
                } : null
            }).ToList();

            return Ok(new
            {
                ConversationId = id,
                ConversationName = conversation?.Name ?? "Беседа",
                ConversationType = conversation?.Type,
                Participants = conversation?.Participants?.Select(p => (object)new
                {
                    p.UserId,
                    UserName = $"{p.User.FirstName} {p.User.LastName}",
                    p.User.Email
                }).ToList() ?? new List<object>(),
                Messages = result,
                TotalMessages = result.Count,
                MessagesWithFiles = result.Count(m => !string.IsNullOrEmpty(m.FileUrl))
            });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении всех сообщений");
            return StatusCode(500, new { message = "Ошибка при получении сообщений", error = ex.Message });
        }
    }

    /// <summary>
    /// Экспортировать переписку в JSON
    /// </summary>
    [HttpGet("conversations/{id}/export/json")]
    public async Task<IActionResult> ExportConversationJson(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var isParticipant = await _context.ConversationParticipants
                .AsNoTracking()
                .AnyAsync(cp => cp.ConversationId == id && cp.UserId == userId && cp.IsActive && !cp.IsDeleted);

            if (!isParticipant)
                return Forbid("Вы не являетесь участником этой беседы");

            var messages = await _context.Messages
                .Include(m => m.Sender)
                .Include(m => m.ReplyToMessage)
                    .ThenInclude(rm => rm != null ? rm.Sender : null!)
                .Where(m => m.ConversationId == id && !m.IsDeleted)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            var conversation = await _context.Conversations
                .Include(c => c.Participants.Where(p => p.IsActive && !p.IsDeleted))
                    .ThenInclude(p => p.User)
                .FirstOrDefaultAsync(c => c.Id == id);

            var exportData = new
            {
                Conversation = new
                {
                    Id = conversation?.Id,
                    Name = conversation?.Name ?? "Беседа",
                    Type = conversation?.Type,
                    CreatedAt = conversation?.CreatedAt,
                    Participants = conversation?.Participants?.Select(p => (object)new
                    {
                        p.UserId,
                        UserName = $"{p.User.FirstName} {p.User.LastName}",
                        Email = p.User.Email,
                        Role = p.Role
                    }).ToList() ?? new List<object>()
                },
                Messages = messages.Select(m => new
                {
                    Id = m.Id,
                    Content = m.Content,
                    Type = m.Type.ToString(),
                    FileUrl = m.FileUrl,
                    FileName = m.FileName,
                    FileSize = m.FileSize,
                    MimeType = m.MimeType,
                    SentAt = m.SentAt,
                    IsEdited = m.IsEdited,
                    EditedAt = m.EditedAt,
                    Sender = new
                    {
                        m.Sender.Id,
                        Name = $"{m.Sender.FirstName} {m.Sender.LastName}",
                        Email = m.Sender.Email
                    },
                    ReplyTo = m.ReplyToMessage != null ? new
                    {
                        m.ReplyToMessage.Id,
                        Content = m.ReplyToMessage.Content
                    } : null
                }),
                ExportDate = DateTime.UtcNow,
                TotalMessages = messages.Count,
                MessagesWithFiles = messages.Count(m => !string.IsNullOrEmpty(m.FileUrl))
            };

            var json = System.Text.Json.JsonSerializer.Serialize(exportData, new System.Text.Json.JsonSerializerOptions
            {
                WriteIndented = true
            });

            var fileName = $"conversation_{id}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.json";
            return File(
                System.Text.Encoding.UTF8.GetBytes(json),
                "application/json",
                fileName
            );
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при экспорте переписки в JSON");
            return StatusCode(500, new { message = "Ошибка при экспорте", error = ex.Message });
        }
    }

    /// <summary>
    /// Экспортировать переписку в CSV
    /// </summary>
    [HttpGet("conversations/{id}/export/csv")]
    public async Task<IActionResult> ExportConversationCsv(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var isParticipant = await _context.ConversationParticipants
                .AsNoTracking()
                .AnyAsync(cp => cp.ConversationId == id && cp.UserId == userId && cp.IsActive && !cp.IsDeleted);

            if (!isParticipant)
                return Forbid("Вы не являетесь участником этой беседы");

            var messages = await _context.Messages
                .AsNoTracking()
                .Include(m => m.Sender)
                .Include(m => m.ReplyToMessage)
                .Where(m => m.ConversationId == id && !m.IsDeleted)
                .OrderBy(m => m.SentAt)
                .ToListAsync();

            var conversation = await _context.Conversations
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == id);

            // Формируем CSV
            var csvLines = new List<string>
            {
                "Дата;Время;Отправитель;Email;Тип;Содержание;Файл;Размер файла;Редактировано"
            };

            foreach (var message in messages)
            {
                var date = message.SentAt.ToString("yyyy-MM-dd");
                var time = message.SentAt.ToString("HH:mm:ss");
                var senderName = $"{message.Sender.FirstName} {message.Sender.LastName}";
                var type = message.Type.ToString();
                var content = (message.Content ?? "").Replace(";", ",").Replace("\n", " ").Replace("\r", "");
                var messageFileName = message.FileName ?? "";
                var fileSize = message.FileSize.HasValue ? $"{message.FileSize / 1024.0:F2} КБ" : "";
                var edited = message.IsEdited ? "Да" : "Нет";

                csvLines.Add($"{date};{time};{senderName};{message.Sender.Email};{type};{content};{messageFileName};{fileSize};{edited}");
            }

            var csv = string.Join("\n", csvLines);
            var fileName = $"conversation_{id}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";
            
            return File(
                System.Text.Encoding.UTF8.GetBytes(csv),
                "text/csv; charset=utf-8",
                fileName
            );
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при экспорте переписки в CSV");
            return StatusCode(500, new { message = "Ошибка при экспорте", error = ex.Message });
        }
    }

    private string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        foreach (var c in invalidChars)
        {
            fileName = fileName.Replace(c, '_');
        }
        return fileName;
    }

    #endregion
}

// DTOs
public class CreatePrivateConversationDto
{
    public Guid UserId { get; set; }
}

public class CreateGroupConversationDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<Guid> ParticipantIds { get; set; } = new();
}

public class UpdateConversationDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
}

public class AddParticipantsDto
{
    public List<Guid> UserIds { get; set; } = new();
}

public class SendMessageDto
{
    public string Content { get; set; } = string.Empty;
    public MessageType? Type { get; set; }
    public string? FileUrl { get; set; }
    public string? FileName { get; set; }
    public long? FileSize { get; set; }
    public string? MimeType { get; set; }
    public Guid? ReplyToMessageId { get; set; }
}

public class SendMessageFormDto
{
    public string? Content { get; set; }
    public MessageType? Type { get; set; }
    public string? TypeStr { get; set; }
    public IFormFile? File { get; set; }
    public string? FileUrl { get; set; }
    public string? FileName { get; set; }
    public long? FileSize { get; set; }
    public string? MimeType { get; set; }
    public Guid? ReplyToMessageId { get; set; }
}

public class EditMessageDto
{
    public string Content { get; set; } = string.Empty;
}

public class AddReactionDto
{
    public string Emoji { get; set; } = string.Empty;
}

