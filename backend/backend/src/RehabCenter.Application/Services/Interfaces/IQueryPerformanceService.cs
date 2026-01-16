namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для анализа и оптимизации производительности запросов
/// </summary>
public interface IQueryPerformanceService
{
    /// <summary>
    /// Анализирует медленные запросы в БД
    /// </summary>
    Task<List<SlowQueryInfo>> AnalyzeSlowQueriesAsync(int thresholdMs = 1000);

    /// <summary>
    /// Получает статистику использования индексов
    /// </summary>
    Task<Dictionary<string, IndexUsageStats>> GetIndexUsageStatsAsync();

    /// <summary>
    /// Рекомендует индексы для оптимизации
    /// </summary>
    Task<List<IndexRecommendation>> GetIndexRecommendationsAsync();
}

public class SlowQueryInfo
{
    public string Query { get; set; } = string.Empty;
    public double AverageExecutionTimeMs { get; set; }
    public long CallCount { get; set; }
    public DateTime LastExecuted { get; set; }
}

public class IndexUsageStats
{
    public string IndexName { get; set; } = string.Empty;
    public long Scans { get; set; }
    public long TuplesRead { get; set; }
    public long TuplesFetched { get; set; }
    public double UsagePercentage { get; set; }
}

public class IndexRecommendation
{
    public string TableName { get; set; } = string.Empty;
    public List<string> Columns { get; set; } = new();
    public string Reason { get; set; } = string.Empty;
    public int EstimatedImprovementPercent { get; set; }
}







