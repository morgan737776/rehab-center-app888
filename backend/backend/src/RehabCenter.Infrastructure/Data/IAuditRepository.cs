using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data;

/// <summary>
/// Репозиторий для работы с AuditLog (изолирован от основного контекста)
/// Используется для асинхронного сохранения логов через очередь
/// </summary>
public interface IAuditRepository
{
    /// <summary>
    /// Сохранить лог аудита (синхронно, используется BackgroundService)
    /// </summary>
    Task SaveAuditLogAsync(AuditLog auditLog, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохранить несколько логов аудита (batch insert)
    /// </summary>
    Task SaveAuditLogsBatchAsync(IEnumerable<AuditLog> auditLogs, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить логи аудита с фильтрами
    /// </summary>
    Task<(List<AuditLog> logs, int totalCount)> GetAuditLogsAsync(
        string? userId = null,
        string? action = null,
        string? entityType = null,
        string? entityId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Удалить старые логи (старше указанного количества дней)
    /// </summary>
    Task<int> CleanupOldAuditLogsAsync(int daysToKeep, CancellationToken cancellationToken = default);
}

