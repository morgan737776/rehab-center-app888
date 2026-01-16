using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data;

/// <summary>
/// Реализация репозитория для работы с AuditLog
/// Использует отдельный контекст для изоляции от основной транзакции
/// </summary>
public class AuditRepository : IAuditRepository
{
    private readonly IDbContextFactory<RehabCenterDbContext> _contextFactory;
    private readonly ILogger<AuditRepository> _logger;

    public AuditRepository(
        IDbContextFactory<RehabCenterDbContext> contextFactory,
        ILogger<AuditRepository> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task SaveAuditLogAsync(AuditLog auditLog, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            context.AuditLogs.Add(auditLog);
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка сохранения AuditLog. Action: {Action}, UserId: {UserId}", 
                auditLog.Action, auditLog.UserId);
            throw;
        }
    }

    public async Task SaveAuditLogsBatchAsync(IEnumerable<AuditLog> auditLogs, CancellationToken cancellationToken = default)
    {
        try
        {
            var logsList = auditLogs.ToList();
            if (!logsList.Any())
                return;

            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            await context.AuditLogs.AddRangeAsync(logsList, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
            
            _logger.LogDebug("Сохранено {Count} логов аудита в batch", logsList.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка batch сохранения AuditLogs. Count: {Count}", 
                auditLogs.Count());
            throw;
        }
    }

    public async Task<(List<AuditLog> logs, int totalCount)> GetAuditLogsAsync(
        string? userId = null,
        string? action = null,
        string? entityType = null,
        string? entityId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
        
        var query = context.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrEmpty(userId))
            query = query.Where(a => a.UserId == userId);

        if (!string.IsNullOrEmpty(action))
            query = query.Where(a => a.Action.Contains(action));

        if (!string.IsNullOrEmpty(entityType))
            query = query.Where(a => a.EntityType == entityType);

        if (!string.IsNullOrEmpty(entityId))
            query = query.Where(a => a.EntityId == entityId);

        if (startDate.HasValue)
            query = query.Where(a => a.Timestamp >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(a => a.Timestamp <= endDate.Value);

        var totalCount = await query.CountAsync(cancellationToken);

        var logs = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (logs, totalCount);
    }

    public async Task<int> CleanupOldAuditLogsAsync(int daysToKeep, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var context = await _contextFactory.CreateDbContextAsync(cancellationToken);
            
            var cutoffDate = DateTime.UtcNow.AddDays(-daysToKeep);
            var logsToDelete = await context.AuditLogs
                .Where(a => a.Timestamp < cutoffDate)
                .ToListAsync(cancellationToken);

            if (!logsToDelete.Any())
                return 0;

            context.AuditLogs.RemoveRange(logsToDelete);
            var deletedCount = await context.SaveChangesAsync(cancellationToken);
            
            _logger.LogInformation("Удалено {Count} старых логов аудита (старше {Days} дней)", 
                deletedCount, daysToKeep);
            
            return deletedCount;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка очистки старых логов аудита");
            throw;
        }
    }
}

