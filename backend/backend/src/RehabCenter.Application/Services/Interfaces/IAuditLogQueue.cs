using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс для очереди логов аудита
/// Позволяет абстрагироваться от конкретной реализации BackgroundService
/// </summary>
public interface IAuditLogQueue
{
    /// <summary>
    /// Добавить лог в очередь для асинхронного сохранения
    /// </summary>
    void EnqueueAuditLog(AuditLog auditLog);
}

