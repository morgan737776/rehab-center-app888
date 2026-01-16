using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;

namespace RehabCenter.API.Hubs;

/// <summary>
/// ⭐ WebSocket для «живого» общения (Document Collaboration v4.1)
/// Hub для совместной работы над клиническими документами в реальном времени
/// </summary>
[Authorize]
public class DocumentCollaborationHub : Hub
{
    private readonly ILogger<DocumentCollaborationHub> _logger;
    private static readonly Dictionary<string, DocumentLock> DocumentLocks = new();
    private static readonly Dictionary<string, List<Collaborator>> DocumentCollaborators = new();

    public DocumentCollaborationHub(ILogger<DocumentCollaborationHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        var userName = Context.User?.FindFirst(ClaimTypes.Name)?.Value ?? "Unknown";

        if (string.IsNullOrEmpty(userId))
        {
            _logger.LogWarning("DocumentCollaborationHub: Connection attempt without valid user identifier");
            return;
        }

        _logger.LogInformation("DocumentCollaborationHub: User {UserId} ({UserName}) connected", userId, userName);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;

        if (!string.IsNullOrEmpty(userId))
        {
            // Освобождаем все блокировки, которые держал этот пользователь
            var locksToRelease = DocumentLocks
                .Where(kvp => kvp.Value.LockedByUserId == userId)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var documentId in locksToRelease)
            {
                await ReleaseLock(documentId);
            }

            // Удаляем пользователя из всех групп документов
            var documentsToLeave = DocumentCollaborators
                .Where(kvp => kvp.Value.Any(c => c.UserId == userId))
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var documentId in documentsToLeave)
            {
                await LeaveDocument(documentId);
            }

            _logger.LogInformation("DocumentCollaborationHub: User {UserId} disconnected", userId);
        }

        await base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Присоединиться к документу для совместной работы
    /// </summary>
    public async Task JoinDocument(string documentId)
    {
        var userId = Context.UserIdentifier;
        var userName = Context.User?.FindFirst(ClaimTypes.Name)?.Value ?? "Unknown";
        var staffId = Context.User?.FindFirst("StaffId")?.Value;

        if (string.IsNullOrEmpty(userId))
        {
            await Clients.Caller.SendAsync("Error", "User not authenticated");
            return;
        }

        // Добавляем пользователя в группу документа
        await Groups.AddToGroupAsync(Context.ConnectionId, $"document-{documentId}");

        // Добавляем в список коллабораторов
        if (!DocumentCollaborators.ContainsKey(documentId))
        {
            DocumentCollaborators[documentId] = new List<Collaborator>();
        }

        var collaborator = new Collaborator
        {
            UserId = userId,
            UserName = userName,
            StaffId = staffId,
            ConnectionId = Context.ConnectionId,
            JoinedAt = DateTime.UtcNow,
        };

        if (!DocumentCollaborators[documentId].Any(c => c.UserId == userId))
        {
            DocumentCollaborators[documentId].Add(collaborator);
        }

        // Уведомляем других пользователей о новом коллабораторе
        await Clients.OthersInGroup($"document-{documentId}").SendAsync("CollaboratorJoined", new
        {
            userId,
            userName,
            staffId,
            timestamp = DateTime.UtcNow,
        });

        // Отправляем текущему пользователю список всех коллабораторов
        await Clients.Caller.SendAsync("CollaboratorsList", DocumentCollaborators[documentId].Select(c => new
        {
            c.UserId,
            c.UserName,
            c.StaffId,
            c.JoinedAt,
        }));

        // Отправляем информацию о блокировке, если документ заблокирован
        if (DocumentLocks.ContainsKey(documentId))
        {
            var lockInfo = DocumentLocks[documentId];
            await Clients.Caller.SendAsync("DocumentLocked", new
            {
                documentId,
                lockedBy = lockInfo.LockedByUserId,
                lockedByUserName = lockInfo.LockedByUserName,
                lockedAt = lockInfo.LockedAt,
            });
        }

        _logger.LogInformation("User {UserId} joined document {DocumentId}", userId, documentId);
    }

    /// <summary>
    /// Покинуть документ
    /// </summary>
    public async Task LeaveDocument(string documentId)
    {
        var userId = Context.UserIdentifier;

        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        // Освобождаем блокировку, если пользователь держал её
        if (DocumentLocks.ContainsKey(documentId) && DocumentLocks[documentId].LockedByUserId == userId)
        {
            await ReleaseLock(documentId);
        }

        // Удаляем из группы
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"document-{documentId}");

        // Удаляем из списка коллабораторов
        if (DocumentCollaborators.ContainsKey(documentId))
        {
            DocumentCollaborators[documentId].RemoveAll(c => c.UserId == userId);
            if (DocumentCollaborators[documentId].Count == 0)
            {
                DocumentCollaborators.Remove(documentId);
            }
        }

        // Уведомляем других пользователей
        await Clients.OthersInGroup($"document-{documentId}").SendAsync("CollaboratorLeft", new
        {
            userId,
            timestamp = DateTime.UtcNow,
        });

        _logger.LogInformation("User {UserId} left document {DocumentId}", userId, documentId);
    }

    /// <summary>
    /// Заблокировать документ для редактирования
    /// </summary>
    public async Task AcquireLock(string documentId, int timeoutMinutes = 30)
    {
        var userId = Context.UserIdentifier;
        var userName = Context.User?.FindFirst(ClaimTypes.Name)?.Value ?? "Unknown";

        if (string.IsNullOrEmpty(userId))
        {
            await Clients.Caller.SendAsync("Error", "User not authenticated");
            return;
        }

        // Проверяем, не заблокирован ли документ другим пользователем
        if (DocumentLocks.ContainsKey(documentId))
        {
            var existingLock = DocumentLocks[documentId];
            if (existingLock.LockedByUserId != userId)
            {
                // Проверяем, не истекла ли блокировка
                if (existingLock.LockedAt.AddMinutes(timeoutMinutes) > DateTime.UtcNow)
                {
                    await Clients.Caller.SendAsync("LockAcquisitionFailed", new
                    {
                        documentId,
                        reason = "Document is locked by another user",
                        lockedBy = existingLock.LockedByUserId,
                        lockedByUserName = existingLock.LockedByUserName,
                        lockedAt = existingLock.LockedAt,
                    });
                    return;
                }
                else
                {
                    // Блокировка истекла, освобождаем её
                    DocumentLocks.Remove(documentId);
                }
            }
            else
            {
                // Пользователь уже держит блокировку, обновляем время
                existingLock.LockedAt = DateTime.UtcNow;
                await Clients.Caller.SendAsync("LockAcquired", new
                {
                    documentId,
                    lockedAt = existingLock.LockedAt,
                });
                return;
            }
        }

        // Создаём новую блокировку
        DocumentLocks[documentId] = new DocumentLock
        {
            DocumentId = documentId,
            LockedByUserId = userId,
            LockedByUserName = userName,
            LockedAt = DateTime.UtcNow,
            TimeoutMinutes = timeoutMinutes,
        };

        // Уведомляем всех пользователей документа о блокировке
        await Clients.Group($"document-{documentId}").SendAsync("DocumentLocked", new
        {
            documentId,
            lockedBy = userId,
            lockedByUserName = userName,
            lockedAt = DocumentLocks[documentId].LockedAt,
        });

        _logger.LogInformation("User {UserId} acquired lock on document {DocumentId}", userId, documentId);
    }

    /// <summary>
    /// Освободить блокировку документа
    /// </summary>
    public async Task ReleaseLock(string documentId)
    {
        var userId = Context.UserIdentifier;

        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        if (DocumentLocks.ContainsKey(documentId) && DocumentLocks[documentId].LockedByUserId == userId)
        {
            DocumentLocks.Remove(documentId);

            // Уведомляем всех пользователей документа о снятии блокировки
            await Clients.Group($"document-{documentId}").SendAsync("DocumentUnlocked", new
            {
                documentId,
                releasedBy = userId,
                timestamp = DateTime.UtcNow,
            });

            _logger.LogInformation("User {UserId} released lock on document {DocumentId}", userId, documentId);
        }
    }

    /// <summary>
    /// Отправить изменения в документе (для real-time синхронизации)
    /// </summary>
    public async Task SendDocumentChange(string documentId, object change)
    {
        var userId = Context.UserIdentifier;

        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        // Проверяем, что пользователь имеет блокировку или является коллаборатором
        var hasLock = DocumentLocks.ContainsKey(documentId) && DocumentLocks[documentId].LockedByUserId == userId;
        var isCollaborator = DocumentCollaborators.ContainsKey(documentId) &&
                             DocumentCollaborators[documentId].Any(c => c.UserId == userId);

        if (!hasLock && !isCollaborator)
        {
            await Clients.Caller.SendAsync("Error", "You must join the document first");
            return;
        }

        // Отправляем изменения другим коллабораторам
        await Clients.OthersInGroup($"document-{documentId}").SendAsync("DocumentChanged", new
        {
            documentId,
            change,
            changedBy = userId,
            timestamp = DateTime.UtcNow,
        });

        _logger.LogDebug("User {UserId} sent change to document {DocumentId}", userId, documentId);
    }

    /// <summary>
    /// Отправить курсор/выделение (для визуальной индикации активности)
    /// </summary>
    public async Task SendCursorPosition(string documentId, object cursorPosition)
    {
        var userId = Context.UserIdentifier;

        if (string.IsNullOrEmpty(userId))
        {
            return;
        }

        // Отправляем позицию курсора другим коллабораторам
        await Clients.OthersInGroup($"document-{documentId}").SendAsync("CursorPositionChanged", new
        {
            documentId,
            cursorPosition,
            userId,
            timestamp = DateTime.UtcNow,
        });
    }

    /// <summary>
    /// Получить список коллабораторов документа
    /// </summary>
    public async Task GetCollaborators(string documentId)
    {
        if (DocumentCollaborators.ContainsKey(documentId))
        {
            await Clients.Caller.SendAsync("CollaboratorsList", DocumentCollaborators[documentId].Select(c => new
            {
                c.UserId,
                c.UserName,
                c.StaffId,
                c.JoinedAt,
            }));
        }
        else
        {
            await Clients.Caller.SendAsync("CollaboratorsList", new object[0]);
        }
    }
}

/// <summary>
/// Информация о блокировке документа
/// </summary>
internal class DocumentLock
{
    public string DocumentId { get; set; } = string.Empty;
    public string LockedByUserId { get; set; } = string.Empty;
    public string LockedByUserName { get; set; } = string.Empty;
    public DateTime LockedAt { get; set; }
    public int TimeoutMinutes { get; set; } = 30;
}

/// <summary>
/// Информация о коллабораторе
/// </summary>
internal class Collaborator
{
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? StaffId { get; set; }
    public string ConnectionId { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
}

