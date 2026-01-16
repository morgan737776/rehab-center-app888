using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для трассировки запросов по Correlation ID
/// Позволяет найти все логи, связанные с одним запросом
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize] // Требуется авторизация, но не обязательно Admin (можно ужесточить позже)
public class TracingController : BaseController
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<TracingController> _logger;

    public TracingController(
        RehabCenterDbContext context,
        ILogger<TracingController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Получить полную трассировку по Correlation ID
    /// </summary>
    [HttpGet("{correlationId}")]
    public async Task<IActionResult> GetTrace(string correlationId)
    {
        var currentCorrelationId = GetCorrelationId();
        
        _logger.LogInformation(
            "Запрос трассировки. CorrelationId: {CorrelationId}, RequestCorrelationId: {RequestCorrelationId}", 
            correlationId, 
            currentCorrelationId);

        try
        {
            // Получаем все записи AuditLog по Correlation ID
            var auditLogs = await _context.AuditLogs
                .Where(a => a.CorrelationId == correlationId)
                .OrderBy(a => a.Timestamp)
                .Select(a => new
                {
                    a.Id,
                    a.Timestamp,
                    a.Action,
                    a.EntityType,
                    a.EntityId,
                    a.UserId,
                    a.UserName,
                    a.IpAddress,
                    a.ChangesJson,
                    Type = "AuditLog"
                })
                .ToListAsync();

            // Формируем результат
            var trace = new
            {
                CorrelationId = correlationId,
                RequestedAt = DateTime.UtcNow,
                RequestedBy = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                TotalRecords = auditLogs.Count,
                TimeRange = auditLogs.Any() ? new
                {
                    Start = auditLogs.Min(a => a.Timestamp),
                    End = auditLogs.Max(a => a.Timestamp),
                    Duration = (auditLogs.Max(a => a.Timestamp) - auditLogs.Min(a => a.Timestamp)).TotalMilliseconds
                } : null,
                Logs = auditLogs,
                Summary = new
                {
                    TotalActions = auditLogs.Count,
                    UniqueUsers = auditLogs.Select(a => a.UserId).Distinct().Count(),
                    UniqueEntities = auditLogs.Select(a => a.EntityType).Distinct().ToList(),
                    Actions = auditLogs.GroupBy(a => a.Action)
                        .Select(g => new { Action = g.Key, Count = g.Count() })
                        .OrderByDescending(x => x.Count)
                        .ToList()
                }
            };

            return Ok(trace);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Ошибка при получении трассировки. CorrelationId: {CorrelationId}", 
                correlationId);
            return StatusCode(500, new { 
                message = "Ошибка при получении трассировки",
                correlationId 
            });
        }
    }

    /// <summary>
    /// Поиск Correlation ID по различным критериям
    /// </summary>
    [HttpGet("search")]
    public async Task<IActionResult> SearchTraces(
        [FromQuery] string? userId = null,
        [FromQuery] string? action = null,
        [FromQuery] string? entityType = null,
        [FromQuery] string? entityId = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _context.AuditLogs
            .Where(a => a.CorrelationId != null)
            .AsQueryable();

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

        var totalCount = await query.Select(a => a.CorrelationId).Distinct().CountAsync();

        var correlationIds = await query
            .Select(a => a.CorrelationId)
            .Distinct()
            .OrderByDescending(c => c)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var traces = new List<object>();
        foreach (var correlationId in correlationIds)
        {
            var logs = await _context.AuditLogs
                .Where(a => a.CorrelationId == correlationId)
                .OrderBy(a => a.Timestamp)
                .Select(a => new
                {
                    a.Timestamp,
                    a.Action,
                    a.EntityType,
                    a.EntityId
                })
                .ToListAsync();

            traces.Add(new
            {
                CorrelationId = correlationId,
                FirstAction = logs.FirstOrDefault()?.Timestamp,
                LastAction = logs.LastOrDefault()?.Timestamp,
                TotalActions = logs.Count,
                Actions = logs.Select(l => l.Action).Distinct().ToList()
            });
        }

        return Ok(new
        {
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
            Traces = traces
        });
    }

    /// <summary>
    /// Получить статистику по Correlation ID
    /// </summary>
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var query = _context.AuditLogs
            .Where(a => a.CorrelationId != null)
            .AsQueryable();

        if (startDate.HasValue)
            query = query.Where(a => a.Timestamp >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(a => a.Timestamp <= endDate.Value);

        var stats = new
        {
            TotalCorrelationIds = await query.Select(a => a.CorrelationId).Distinct().CountAsync(),
            TotalLogs = await query.CountAsync(),
            AverageLogsPerCorrelationId = await query.CountAsync() / (double)Math.Max(1, await query.Select(a => a.CorrelationId).Distinct().CountAsync()),
            MostActiveCorrelationIds = await query
                .GroupBy(a => a.CorrelationId)
                .Select(g => new { CorrelationId = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(10)
                .ToListAsync(),
            ActionsDistribution = await query
                .GroupBy(a => a.Action)
                .Select(g => new { Action = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(10)
                .ToListAsync()
        };

        return Ok(stats);
    }
}

