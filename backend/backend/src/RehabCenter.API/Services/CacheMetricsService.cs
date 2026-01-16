using Prometheus;

namespace RehabCenter.API.Services;

/// <summary>
/// Сервис для сбора метрик кэша
/// </summary>
public static class CacheMetricsService
{
    private static readonly Counter CacheHits = Metrics
        .CreateCounter("cache_hits_total", "Общее количество попаданий в кэш", new[] { "cache_type" });

    private static readonly Counter CacheMisses = Metrics
        .CreateCounter("cache_misses_total", "Общее количество промахов кэша", new[] { "cache_type" });

    private static readonly Counter CacheSets = Metrics
        .CreateCounter("cache_sets_total", "Общее количество записей в кэш", new[] { "cache_type" });

    private static readonly Counter CacheDeletes = Metrics
        .CreateCounter("cache_deletes_total", "Общее количество удалений из кэша", new[] { "cache_type" });

    private static readonly Histogram CacheOperationDuration = Metrics
        .CreateHistogram("cache_operation_duration_seconds", "Длительность операций с кэшем в секундах", new[] { "operation", "cache_type" });

    public static void RecordCacheHit(string cacheType = "redis")
    {
        CacheHits.WithLabels(cacheType).Inc();
    }

    public static void RecordCacheMiss(string cacheType = "redis")
    {
        CacheMisses.WithLabels(cacheType).Inc();
    }

    public static void RecordCacheSet(string cacheType = "redis")
    {
        CacheSets.WithLabels(cacheType).Inc();
    }

    public static void RecordCacheDelete(string cacheType = "redis")
    {
        CacheDeletes.WithLabels(cacheType).Inc();
    }

    public static IDisposable StartCacheOperationTimer(string operation, string cacheType = "redis")
    {
        return CacheOperationDuration.WithLabels(operation, cacheType).NewTimer();
    }
}

