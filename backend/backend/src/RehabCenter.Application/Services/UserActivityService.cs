using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

public class UserActivityService : IUserActivityService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<UserActivityService> _logger;

    public UserActivityService(
        RehabCenterDbContext context,
        ILogger<UserActivityService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task LogActivityAsync(
        Guid userId,
        string action,
        string? description = null,
        string? ipAddress = null,
        string? userAgent = null,
        string? entityType = null,
        Guid? entityId = null)
    {
        try
        {
            var log = new UserActivityLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                Action = action,
                Description = description,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                EntityType = entityType,
                EntityId = entityId,
                CreatedAt = DateTime.UtcNow
            };

            _context.UserActivityLogs.Add(log);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при записи активности пользователя {UserId}, действие: {Action}", userId, action);
            // Не пробрасываем исключение, чтобы не нарушить основной поток
        }
    }

    public async Task<List<UserActivityLog>> GetUserActivityAsync(
        Guid userId,
        DateTime? startDate = null,
        DateTime? endDate = null,
        string? action = null,
        int page = 1,
        int pageSize = 50)
    {
        var query = _context.UserActivityLogs
            .Where(log => log.UserId == userId)
            .AsQueryable();

        if (startDate.HasValue)
            query = query.Where(log => log.CreatedAt >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(log => log.CreatedAt <= endDate.Value);

        if (!string.IsNullOrEmpty(action))
            query = query.Where(log => log.Action == action);

        return await query
            .OrderByDescending(log => log.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<List<UserActivityLog>> GetRecentActivityAsync(Guid userId, int count = 10)
    {
        return await _context.UserActivityLogs
            .Where(log => log.UserId == userId)
            .OrderByDescending(log => log.CreatedAt)
            .Take(count)
            .ToListAsync();
    }
}





