using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Infrastructure.Data.Entities;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.Application.Services;

/// <summary>
/// Реализация сервиса логирования интеграций
/// </summary>
public class IntegrationLogService : IIntegrationLogService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<IntegrationLogService> _logger;

    public IntegrationLogService(
        RehabCenterDbContext context,
        ILogger<IntegrationLogService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<Guid> LogRequestAsync(
        string integrationType,
        string operation,
        string direction,
        Guid? entityId = null,
        string? entityType = null,
        string? externalId = null,
        string? requestUrl = null,
        string? httpMethod = null,
        string? requestBody = null,
        string? metadata = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var log = new IntegrationLog
            {
                IntegrationType = integrationType,
                Direction = direction,
                Operation = operation,
                Status = "Pending",
                EntityId = entityId,
                EntityType = entityType,
                ExternalId = externalId,
                RequestUrl = requestUrl,
                HttpMethod = httpMethod,
                RequestBody = requestBody,
                Metadata = metadata,
                RequestTimestamp = DateTime.UtcNow
            };

            _context.IntegrationLogs.Add(log);
            await _context.SaveChangesAsync(cancellationToken);

            return log.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error logging integration request: {IntegrationType}, {Operation}",
                integrationType, operation);
            throw;
        }
    }

    public async Task LogResponseAsync(
        Guid logId,
        string status,
        int? httpStatusCode = null,
        string? responseBody = null,
        string? errorMessage = null,
        string? errorStackTrace = null,
        long? durationMs = null,
        int retryCount = 0,
        string? backgroundJobId = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var log = await _context.IntegrationLogs.FindAsync(new object[] { logId }, cancellationToken);
            if (log == null)
            {
                _logger.LogWarning("Integration log {LogId} not found", logId);
                return;
            }

            log.Status = status;
            log.HttpStatusCode = httpStatusCode;
            log.ResponseBody = responseBody;
            log.ErrorMessage = errorMessage;
            log.ErrorStackTrace = errorStackTrace;
            log.DurationMs = durationMs;
            log.RetryCount = retryCount;
            log.BackgroundJobId = backgroundJobId;
            log.ResponseTimestamp = DateTime.UtcNow;
            log.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging integration response for log {LogId}", logId);
            throw;
        }
    }

    public async Task<List<IntegrationLogDto>> GetLogsByEntityAsync(
        Guid entityId,
        string? entityType = null,
        string? integrationType = null,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var query = _context.IntegrationLogs
                .AsNoTracking()
                .Where(l => l.EntityId == entityId && !l.IsDeleted);

            if (!string.IsNullOrEmpty(entityType))
            {
                query = query.Where(l => l.EntityType == entityType);
            }

            if (!string.IsNullOrEmpty(integrationType))
            {
                query = query.Where(l => l.IntegrationType == integrationType);
            }

            var logs = await query
                .OrderByDescending(l => l.RequestTimestamp)
                .Take(limit)
                .Select(l => new IntegrationLogDto
                {
                    Id = l.Id,
                    IntegrationType = l.IntegrationType,
                    Direction = l.Direction,
                    Operation = l.Operation,
                    Status = l.Status,
                    EntityId = l.EntityId,
                    EntityType = l.EntityType,
                    ExternalId = l.ExternalId,
                    RequestTimestamp = l.RequestTimestamp,
                    ResponseTimestamp = l.ResponseTimestamp,
                    DurationMs = l.DurationMs,
                    RetryCount = l.RetryCount,
                    ErrorMessage = l.ErrorMessage
                })
                .ToListAsync(cancellationToken);

            return logs;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error getting integration logs for entity {EntityId}",
                entityId);
            throw;
        }
    }
}

