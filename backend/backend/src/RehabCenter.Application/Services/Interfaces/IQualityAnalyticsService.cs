using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

public interface IQualityAnalyticsService
{
    // Расчет показателей
    Task<QualityMetricValue> CalculateIndicatorValueAsync(Guid indicatorId, DateTime periodStart, DateTime periodEnd);
    Task<List<QualityMetricValue>> CalculateAllActiveIndicatorsAsync(DateTime periodStart, DateTime periodEnd);
    
    // Дашборд и статистика
    Task<QualityDashboardDto> GetDashboardDataAsync(DateTime? startDate, DateTime? endDate);
    Task<List<QualityIndicatorSummaryDto>> GetIndicatorsSummaryAsync(string? category);
    Task<QualityTrendDto> GetIndicatorTrendAsync(Guid indicatorId, int months);
    
    // Анализ инцидентов
    Task<IncidentAnalyticsDto> GetIncidentAnalyticsAsync(DateTime startDate, DateTime endDate);
    Task<List<IncidentByCategoryDto>> GetIncidentsByCategoryAsync(DateTime startDate, DateTime endDate);
    
    // Анализ удовлетворенности
    Task<SatisfactionAnalyticsDto> GetSatisfactionAnalyticsAsync(DateTime startDate, DateTime endDate);
    
    // Соответствие стандартам
    Task<ComplianceAnalyticsDto> GetComplianceAnalyticsAsync(Guid? standardId, DateTime startDate, DateTime endDate);
}

public class QualityDashboardDto
{
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public int TotalIndicators { get; set; }
    public int IndicatorsOnTarget { get; set; }
    public int IndicatorsBelowTarget { get; set; }
    public List<QualityIndicatorSummaryDto> TopIndicators { get; set; } = new();
    public List<IncidentSummaryDto> RecentIncidents { get; set; } = new();
    public List<ImprovementPlanSummaryDto> ActivePlans { get; set; } = new();
    public SatisfactionSummaryDto? Satisfaction { get; set; }
}

public class QualityIndicatorSummaryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal? CurrentValue { get; set; }
    public decimal? TargetValue { get; set; }
    public string Status { get; set; } = string.Empty; // OnTarget, BelowTarget, AboveTarget
    public DateTime? LastCalculated { get; set; }
    public decimal? TrendPercentage { get; set; } // Изменение к предыдущему периоду
}

public class QualityTrendDto
{
    public Guid IndicatorId { get; set; }
    public string IndicatorName { get; set; } = string.Empty;
    public List<TrendPointDto> Points { get; set; } = new();
    public decimal? AverageValue { get; set; }
    public decimal? TargetValue { get; set; }
}

public class TrendPointDto
{
    public DateTime Date { get; set; }
    public decimal Value { get; set; }
}

public class IncidentAnalyticsDto
{
    public int TotalIncidents { get; set; }
    public int CriticalIncidents { get; set; }
    public int ResolvedIncidents { get; set; }
    public int OpenIncidents { get; set; }
    public double AverageResolutionTimeHours { get; set; }
    public List<IncidentByCategoryDto> ByCategory { get; set; } = new();
    public List<IncidentBySeverityDto> BySeverity { get; set; } = new();
}

public class IncidentByCategoryDto
{
    public string Category { get; set; } = string.Empty;
    public int Count { get; set; }
    public int CriticalCount { get; set; }
}

public class IncidentBySeverityDto
{
    public string Severity { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class IncidentSummaryDto
{
    public Guid Id { get; set; }
    public string IncidentNumber { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Severity { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime IncidentDate { get; set; }
}

public class ImprovementPlanSummaryDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal? Progress { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime? PlannedEndDate { get; set; }
}

public class SatisfactionSummaryDto
{
    public decimal? AverageScore { get; set; }
    public int TotalResponses { get; set; }
    public Dictionary<string, int> RatingsDistribution { get; set; } = new();
}

public class SatisfactionAnalyticsDto
{
    public decimal? OverallAverage { get; set; }
    public int TotalResponses { get; set; }
    public List<SatisfactionByQuestionDto> ByQuestion { get; set; } = new();
    public List<SatisfactionTrendDto> Trend { get; set; } = new();
}

public class SatisfactionByQuestionDto
{
    public Guid QuestionId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public decimal? AverageScore { get; set; }
    public int ResponseCount { get; set; }
}

public class SatisfactionTrendDto
{
    public DateTime Period { get; set; }
    public decimal? AverageScore { get; set; }
    public int ResponseCount { get; set; }
}

public class ComplianceAnalyticsDto
{
    public int TotalChecks { get; set; }
    public int Compliant { get; set; }
    public int NonCompliant { get; set; }
    public int Partial { get; set; }
    public double ComplianceRate { get; set; }
    public List<ComplianceByStandardDto> ByStandard { get; set; } = new();
}

public class ComplianceByStandardDto
{
    public Guid StandardId { get; set; }
    public string StandardName { get; set; } = string.Empty;
    public int TotalChecks { get; set; }
    public int Compliant { get; set; }
    public double ComplianceRate { get; set; }
}





