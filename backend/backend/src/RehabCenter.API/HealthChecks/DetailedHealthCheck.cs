using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.API.HealthChecks;

/// <summary>
/// Детальный health check с информацией о состоянии системы
/// </summary>
public class DetailedHealthCheck : IHealthCheck
{
    private readonly RehabCenterDbContext _context;
    private readonly ICacheService? _cache;
    private readonly ILogger<DetailedHealthCheck> _logger;

    public DetailedHealthCheck(
        RehabCenterDbContext context,
        ILogger<DetailedHealthCheck> logger,
        ICacheService? cache = null)
    {
        _context = context;
        _logger = logger;
        _cache = cache;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var data = new Dictionary<string, object>
            {
                ["timestamp"] = DateTime.UtcNow,
                ["memory_usage_mb"] = Math.Round(GC.GetTotalMemory(false) / 1048576.0, 2)
            };

            // Проверка БД
            var dbStartTime = DateTime.UtcNow;
            var canConnect = await _context.Database.CanConnectAsync(cancellationToken);
            var dbResponseTime = (DateTime.UtcNow - dbStartTime).TotalMilliseconds;
            
            data["database_connected"] = canConnect;
            data["database_response_time_ms"] = Math.Round(dbResponseTime, 2);

            if (!canConnect)
            {
                return HealthCheckResult.Unhealthy(
                    "Database connection failed",
                    null,
                    data);
            }

            // Проверка кеша (если доступен)
            if (_cache != null)
            {
                try
                {
                    var cacheTestKey = $"health_check_{Guid.NewGuid()}";
                    var cacheTestValue = "test";
                    
                    var cacheStartTime = DateTime.UtcNow;
                    await _cache.SetAsync(cacheTestKey, cacheTestValue, TimeSpan.FromSeconds(10));
                    var cached = await _cache.GetAsync<string>(cacheTestKey);
                    await _cache.RemoveAsync(cacheTestKey);
                    var cacheResponseTime = (DateTime.UtcNow - cacheStartTime).TotalMilliseconds;
                    
                    data["cache_available"] = cached == cacheTestValue;
                    data["cache_response_time_ms"] = Math.Round(cacheResponseTime, 2);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Cache health check failed");
                    data["cache_available"] = false;
                    data["cache_error"] = ex.Message;
                }
            }

            // Статистика памяти
            data["gen0_collections"] = GC.CollectionCount(0);
            data["gen1_collections"] = GC.CollectionCount(1);
            data["gen2_collections"] = GC.CollectionCount(2);

            // Определение статуса здоровья
            var isHealthy = canConnect;
            var isDegraded = data.ContainsKey("cache_available") && 
                           data["cache_available"] is bool cacheAvailable && 
                           !cacheAvailable;

            if (isDegraded)
            {
                return HealthCheckResult.Degraded(
                    "System is operational but cache is unavailable",
                    null,
                    data);
            }

            return HealthCheckResult.Healthy(
                "System is healthy",
                data);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check failed");
            return HealthCheckResult.Unhealthy(
                "Health check failed",
                ex);
        }
    }
}

