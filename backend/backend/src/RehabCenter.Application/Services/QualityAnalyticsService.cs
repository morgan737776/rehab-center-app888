using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

public class QualityAnalyticsService : IQualityAnalyticsService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<QualityAnalyticsService> _logger;

    public QualityAnalyticsService(
        RehabCenterDbContext context,
        ILogger<QualityAnalyticsService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<QualityMetricValue> CalculateIndicatorValueAsync(Guid indicatorId, DateTime periodStart, DateTime periodEnd)
    {
        var indicator = await _context.QualityIndicators
            .FirstOrDefaultAsync(qi => qi.Id == indicatorId && !qi.IsDeleted && qi.IsActive);

        if (indicator == null)
            throw new KeyNotFoundException($"Quality indicator {indicatorId} not found");

        decimal value = 0;

        // Базовая логика расчета на основе DataSource
        switch (indicator.DataSource)
        {
            case "Appointments":
                value = await CalculateFromAppointmentsAsync(indicator, periodStart, periodEnd);
                break;
            case "Patients":
                value = await CalculateFromPatientsAsync(indicator, periodStart, periodEnd);
                break;
            case "Courses":
                value = await CalculateFromCoursesAsync(indicator, periodStart, periodEnd);
                break;
            case "Incidents":
                value = await CalculateFromIncidentsAsync(indicator, periodStart, periodEnd);
                break;
            case "Satisfaction":
                value = await CalculateFromSatisfactionAsync(indicator, periodStart, periodEnd);
                break;
            default:
                _logger.LogWarning("Unknown data source: {DataSource}", indicator.DataSource);
                break;
        }

        // Определение статуса
        string status = DetermineStatus(value, indicator);
        string assessment = AssessValue(value, indicator);

        var metricValue = new QualityMetricValue
        {
            QualityIndicatorId = indicatorId,
            MeasurementDate = DateTime.UtcNow,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            Value = value,
            Status = "Calculated",
            Assessment = assessment
        };

        _context.QualityMetricValues.Add(metricValue);
        await _context.SaveChangesAsync();

        return metricValue;
    }

    public async Task<List<QualityMetricValue>> CalculateAllActiveIndicatorsAsync(DateTime periodStart, DateTime periodEnd)
    {
        var indicators = await _context.QualityIndicators
            .Where(qi => !qi.IsDeleted && qi.IsActive && qi.IsAutoCalculated)
            .ToListAsync();

        var results = new List<QualityMetricValue>();

        foreach (var indicator in indicators)
        {
            try
            {
                var value = await CalculateIndicatorValueAsync(indicator.Id, periodStart, periodEnd);
                results.Add(value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating indicator {IndicatorId}", indicator.Id);
            }
        }

        return results;
    }

    public async Task<QualityDashboardDto> GetDashboardDataAsync(DateTime? startDate, DateTime? endDate)
    {
        var start = startDate ?? DateTime.UtcNow.AddMonths(-1);
        var end = endDate ?? DateTime.UtcNow;

        var indicators = await _context.QualityIndicators
            .Where(qi => !qi.IsDeleted && qi.IsActive)
            .ToListAsync();

        List<QualityMetricValue> latestValues = new();
        try
        {
            latestValues = await _context.QualityMetricValues
                .Where(qmv => qmv.PeriodStart >= start && qmv.PeriodEnd <= end)
                .GroupBy(qmv => qmv.QualityIndicatorId)
                .Select(g => g.OrderByDescending(qmv => qmv.MeasurementDate).First())
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "QualityMetricValues table not available yet");
        }

        var indicatorsOnTarget = latestValues.Count(v =>
        {
            var indicator = indicators.FirstOrDefault(i => i.Id == v.QualityIndicatorId);
            return indicator != null && IsOnTarget(v.Value, indicator);
        });

        var topIndicators = latestValues
            .Select(v => new QualityIndicatorSummaryDto
            {
                Id = v.QualityIndicatorId,
                Name = indicators.FirstOrDefault(i => i.Id == v.QualityIndicatorId)?.Name ?? "",
                Code = indicators.FirstOrDefault(i => i.Id == v.QualityIndicatorId)?.Code ?? "",
                Category = indicators.FirstOrDefault(i => i.Id == v.QualityIndicatorId)?.Category ?? "",
                CurrentValue = v.Value,
                TargetValue = indicators.FirstOrDefault(i => i.Id == v.QualityIndicatorId)?.TargetValue,
                Status = indicators.FirstOrDefault(i => i.Id == v.QualityIndicatorId) != null
                    ? IsOnTarget(v.Value, indicators.First(i => i.Id == v.QualityIndicatorId)) ? "OnTarget" : "BelowTarget"
                    : "Unknown",
                LastCalculated = v.MeasurementDate
            })
            .OrderByDescending(i => i.LastCalculated)
            .Take(10)
            .ToList();

        var recentIncidents = await _context.QualityIncidents
            .Where(qi => !qi.IsDeleted && qi.IncidentDate >= start)
            .OrderByDescending(qi => qi.IncidentDate)
            .Take(10)
            .Select(qi => new IncidentSummaryDto
            {
                Id = qi.Id,
                IncidentNumber = qi.IncidentNumber,
                Title = qi.Title,
                Type = qi.Type,
                Severity = qi.Severity,
                Status = qi.Status,
                IncidentDate = qi.IncidentDate
            })
            .ToListAsync();

        List<ImprovementPlanSummaryDto> activePlans = new();
        try
        {
            activePlans = await _context.QualityImprovementPlans
                .Where(qip => !qip.IsDeleted && qip.Status == "InProgress")
                .Select(qip => new ImprovementPlanSummaryDto
                {
                    Id = qip.Id,
                    Name = qip.Name,
                    Status = qip.Status,
                    Progress = qip.Progress,
                    StartDate = qip.StartDate,
                    PlannedEndDate = qip.PlannedEndDate
                })
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "QualityImprovementPlans table not available yet");
        }

        SatisfactionSummaryDto? satisfaction = null;
        try
        {
            satisfaction = await GetSatisfactionSummaryAsync(start, end);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "SurveyResponses table not available yet");
        }

        return new QualityDashboardDto
        {
            PeriodStart = start,
            PeriodEnd = end,
            TotalIndicators = indicators.Count,
            IndicatorsOnTarget = indicatorsOnTarget,
            IndicatorsBelowTarget = latestValues.Count - indicatorsOnTarget,
            TopIndicators = topIndicators,
            RecentIncidents = recentIncidents,
            ActivePlans = activePlans,
            Satisfaction = satisfaction
        };
    }

    public async Task<List<QualityIndicatorSummaryDto>> GetIndicatorsSummaryAsync(string? category)
    {
        var query = _context.QualityIndicators
            .Where(qi => !qi.IsDeleted && qi.IsActive)
            .AsQueryable();

        if (!string.IsNullOrEmpty(category))
            query = query.Where(qi => qi.Category == category);

        var indicators = await query.ToListAsync();

        var latestValues = await _context.QualityMetricValues
            .Where(qmv => indicators.Select(i => i.Id).Contains(qmv.QualityIndicatorId))
            .GroupBy(qmv => qmv.QualityIndicatorId)
            .Select(g => g.OrderByDescending(qmv => qmv.MeasurementDate).First())
            .ToListAsync();

        return indicators.Select(i =>
        {
            var latest = latestValues.FirstOrDefault(lv => lv.QualityIndicatorId == i.Id);
            return new QualityIndicatorSummaryDto
            {
                Id = i.Id,
                Name = i.Name,
                Code = i.Code,
                Category = i.Category,
                CurrentValue = latest?.Value,
                TargetValue = i.TargetValue,
                Status = latest != null ? (IsOnTarget(latest.Value, i) ? "OnTarget" : "BelowTarget") : "NotCalculated",
                LastCalculated = latest?.MeasurementDate
            };
        }).ToList();
    }

    public async Task<QualityTrendDto> GetIndicatorTrendAsync(Guid indicatorId, int months)
    {
        var indicator = await _context.QualityIndicators.FindAsync(indicatorId);
        if (indicator == null)
            throw new KeyNotFoundException($"Indicator {indicatorId} not found");

        var startDate = DateTime.UtcNow.AddMonths(-months);
        var values = await _context.QualityMetricValues
            .Where(qmv => qmv.QualityIndicatorId == indicatorId && qmv.MeasurementDate >= startDate)
            .OrderBy(qmv => qmv.MeasurementDate)
            .ToListAsync();

        return new QualityTrendDto
        {
            IndicatorId = indicatorId,
            IndicatorName = indicator.Name,
            Points = values.Select(v => new TrendPointDto
            {
                Date = v.MeasurementDate,
                Value = v.Value
            }).ToList(),
            AverageValue = values.Any() ? values.Average(v => v.Value) : null,
            TargetValue = indicator.TargetValue
        };
    }

    public async Task<IncidentAnalyticsDto> GetIncidentAnalyticsAsync(DateTime startDate, DateTime endDate)
    {
        var incidents = await _context.QualityIncidents
            .Where(qi => !qi.IsDeleted && qi.IncidentDate >= startDate && qi.IncidentDate <= endDate)
            .ToListAsync();

        var byCategory = incidents
            .GroupBy(qi => qi.Category ?? "Не указана")
            .Select(g => new IncidentByCategoryDto
            {
                Category = g.Key,
                Count = g.Count(),
                CriticalCount = g.Count(i => i.Severity == "Critical")
            })
            .ToList();

        var bySeverity = incidents
            .GroupBy(qi => qi.Severity)
            .Select(g => new IncidentBySeverityDto
            {
                Severity = g.Key,
                Count = g.Count()
            })
            .ToList();

        var resolved = incidents.Where(i => i.Status == "Resolved" || i.Status == "Closed").ToList();
        var resolvedWithDates = resolved.Where(i => i.ResolvedAt.HasValue).ToList();
        var avgResolutionHours = resolvedWithDates.Any()
            ? resolvedWithDates.Average(i => (i.ResolvedAt!.Value - i.IncidentDate).TotalHours)
            : 0.0;

        return new IncidentAnalyticsDto
        {
            TotalIncidents = incidents.Count,
            CriticalIncidents = incidents.Count(i => i.Severity == "Critical"),
            ResolvedIncidents = resolved.Count,
            OpenIncidents = incidents.Count(i => i.Status == "New" || i.Status == "InProgress"),
            AverageResolutionTimeHours = avgResolutionHours,
            ByCategory = byCategory,
            BySeverity = bySeverity
        };
    }

    public async Task<List<IncidentByCategoryDto>> GetIncidentsByCategoryAsync(DateTime startDate, DateTime endDate)
    {
        var incidents = await _context.QualityIncidents
            .Where(qi => !qi.IsDeleted && qi.IncidentDate >= startDate && qi.IncidentDate <= endDate)
            .ToListAsync();

        return incidents
            .GroupBy(qi => qi.Category ?? "Не указана")
            .Select(g => new IncidentByCategoryDto
            {
                Category = g.Key,
                Count = g.Count(),
                CriticalCount = g.Count(i => i.Severity == "Critical")
            })
            .ToList();
    }

    public async Task<SatisfactionAnalyticsDto> GetSatisfactionAnalyticsAsync(DateTime startDate, DateTime endDate)
    {
        var responses = await _context.SurveyResponses
            .Where(sr => !sr.IsDeleted && sr.SubmittedAt >= startDate && sr.SubmittedAt <= endDate)
            .Include(sr => sr.Answers)
                .ThenInclude(sa => sa.Question)
            .ToListAsync();

        var overallAverage = responses
            .Where(r => r.OverallScore.HasValue)
            .Select(r => r.OverallScore!.Value)
            .DefaultIfEmpty(0)
            .Average();

        var byQuestion = responses
            .SelectMany(r => r.Answers.Where(a => a.Score.HasValue))
            .GroupBy(a => a.QuestionId)
            .Select(g => new SatisfactionByQuestionDto
            {
                QuestionId = g.Key,
                QuestionText = g.First().Question.QuestionText,
                AverageScore = (decimal?)g.Average(a => (double)a.Score!.Value),
                ResponseCount = g.Count()
            })
            .ToList();

        var trend = responses
            .Where(r => r.OverallScore.HasValue)
            .GroupBy(r => new { r.SubmittedAt.Year, r.SubmittedAt.Month })
            .Select(g => new SatisfactionTrendDto
            {
                Period = new DateTime(g.Key.Year, g.Key.Month, 1),
                AverageScore = (decimal?)g.Average(r => (double)r.OverallScore!.Value),
                ResponseCount = g.Count()
            })
            .OrderBy(t => t.Period)
            .ToList();

        return new SatisfactionAnalyticsDto
        {
            OverallAverage = overallAverage > 0 ? (decimal?)overallAverage : null,
            TotalResponses = responses.Count,
            ByQuestion = byQuestion,
            Trend = trend
        };
    }

    public async Task<ComplianceAnalyticsDto> GetComplianceAnalyticsAsync(Guid? standardId, DateTime startDate, DateTime endDate)
    {
        var query = _context.ComplianceChecks
            .Where(cc => !cc.IsDeleted && cc.CheckDate >= startDate && cc.CheckDate <= endDate)
            .AsQueryable();

        if (standardId.HasValue)
            query = query.Where(cc => cc.QualityStandardId == standardId.Value);

        var checks = await query
            .Include(cc => cc.QualityStandard)
            .ToListAsync();

        var compliant = checks.Count(c => c.Result == "Compliant");
        var nonCompliant = checks.Count(c => c.Result == "NonCompliant");
        var partial = checks.Count(c => c.Result == "Partial");

        var byStandard = checks
            .GroupBy(c => c.QualityStandardId)
            .Select(g => new ComplianceByStandardDto
            {
                StandardId = g.Key,
                StandardName = g.First().QualityStandard?.Name ?? "",
                TotalChecks = g.Count(),
                Compliant = g.Count(c => c.Result == "Compliant"),
                ComplianceRate = g.Count() > 0 ? (double)g.Count(c => c.Result == "Compliant") / g.Count() * 100 : 0
            })
            .ToList();

        return new ComplianceAnalyticsDto
        {
            TotalChecks = checks.Count,
            Compliant = compliant,
            NonCompliant = nonCompliant,
            Partial = partial,
            ComplianceRate = checks.Count > 0 ? (double)compliant / checks.Count * 100 : 0,
            ByStandard = byStandard
        };
    }

    // Приватные методы расчета
    private async Task<decimal> CalculateFromAppointmentsAsync(QualityIndicator indicator, DateTime start, DateTime end)
    {
        // Пример: процент завершенных назначений
        var total = await _context.Appointments
            .CountAsync(a => a.ScheduledDateTime >= start && a.ScheduledDateTime <= end && !a.IsDeleted);

        var completed = await _context.Appointments
            .CountAsync(a => a.ScheduledDateTime >= start && a.ScheduledDateTime <= end 
                && a.Status == Core.Enums.AppointmentStatus.Completed && !a.IsDeleted);

        return total > 0 ? (decimal)completed / total * 100 : 0;
    }

    private async Task<decimal> CalculateFromPatientsAsync(QualityIndicator indicator, DateTime start, DateTime end)
    {
        // Пример: среднее количество пациентов
        var count = await _context.Patients
            .CountAsync(p => p.CreatedAt >= start && p.CreatedAt <= end && !p.IsDeleted);

        return count;
    }

    private async Task<decimal> CalculateFromCoursesAsync(QualityIndicator indicator, DateTime start, DateTime end)
    {
        // Пример: процент успешно завершенных курсов
        var total = await _context.RehabilitationCourses
            .CountAsync(rc => rc.StartDate >= start && rc.StartDate <= end && !rc.IsDeleted);

        var completed = await _context.RehabilitationCourses
            .CountAsync(rc => rc.StartDate >= start && rc.StartDate <= end 
                && rc.Status == Core.Enums.CourseStatus.Completed && !rc.IsDeleted);

        return total > 0 ? (decimal)completed / total * 100 : 0;
    }

    private async Task<decimal> CalculateFromIncidentsAsync(QualityIndicator indicator, DateTime start, DateTime end)
    {
        // Пример: количество инцидентов
        var count = await _context.QualityIncidents
            .CountAsync(qi => qi.IncidentDate >= start && qi.IncidentDate <= end && !qi.IsDeleted);

        return count;
    }

    private async Task<decimal> CalculateFromSatisfactionAsync(QualityIndicator indicator, DateTime start, DateTime end)
    {
        // Пример: средняя оценка удовлетворенности
        var responses = await _context.SurveyResponses
            .Where(sr => sr.SubmittedAt >= start && sr.SubmittedAt <= end 
                && sr.OverallScore.HasValue && !sr.IsDeleted)
            .Select(sr => sr.OverallScore!.Value)
            .ToListAsync();

        return responses.Any() ? (decimal)responses.Average() : 0;
    }

    private bool IsOnTarget(decimal value, QualityIndicator indicator)
    {
        if (!indicator.TargetValue.HasValue)
            return true;

        if (indicator.HigherIsBetter)
            return value >= (indicator.MinimumAcceptable ?? indicator.TargetValue.Value);
        else
            return value <= (indicator.MaximumAcceptable ?? indicator.TargetValue.Value);
    }

    private string DetermineStatus(decimal value, QualityIndicator indicator)
    {
        if (IsOnTarget(value, indicator))
            return "OnTarget";
        
        if (indicator.HigherIsBetter && value < (indicator.MinimumAcceptable ?? 0))
            return "BelowTarget";
        
        if (!indicator.HigherIsBetter && value > (indicator.MaximumAcceptable ?? decimal.MaxValue))
            return "AboveTarget";

        return "Warning";
    }

    private string AssessValue(decimal value, QualityIndicator indicator)
    {
        if (!indicator.TargetValue.HasValue)
            return "Unknown";

        var percentage = indicator.HigherIsBetter
            ? (value / indicator.TargetValue.Value * 100)
            : (indicator.TargetValue.Value / value * 100);

        if (percentage >= 95)
            return "Excellent";
        if (percentage >= 85)
            return "Good";
        if (percentage >= 70)
            return "Acceptable";
        if (percentage >= 50)
            return "Poor";
        
        return "Critical";
    }

    private async Task<SatisfactionSummaryDto?> GetSatisfactionSummaryAsync(DateTime start, DateTime end)
    {
        var responses = await _context.SurveyResponses
            .Where(sr => sr.SubmittedAt >= start && sr.SubmittedAt <= end 
                && sr.OverallScore.HasValue && !sr.IsDeleted)
            .ToListAsync();

        if (!responses.Any())
            return null;

        var ratings = responses
            .Where(r => !string.IsNullOrEmpty(r.OverallRating))
            .GroupBy(r => r.OverallRating!)
            .ToDictionary(g => g.Key, g => g.Count());

        return new SatisfactionSummaryDto
        {
            AverageScore = (decimal)responses.Average(r => r.OverallScore!.Value),
            TotalResponses = responses.Count,
            RatingsDistribution = ratings
        };
    }
}

