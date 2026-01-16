using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Core.Entities;
using RehabCenter.API.Helpers;
using Microsoft.Extensions.Logging;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/mobile-rehab-statistics")]
[Authorize]
public class MobileRehabStatisticsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<MobileRehabStatisticsController>? _logger;

    public MobileRehabStatisticsController(RehabCenterDbContext context, ILogger<MobileRehabStatisticsController>? logger = null)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Статистика по выездам за период
    /// </summary>
    [HttpGet("visits")]
    public async Task<IActionResult> GetVisitsStatistics(
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        [FromQuery] Guid? brigadeId)
    {
        try
        {
            var query = _context.MobileVisits
                .Where(v => !v.IsDeleted)
                .Include(v => v.MobileBrigade)
                .Include(v => v.Patient)
                .AsQueryable();

            if (dateFrom.HasValue)
            {
                var dateFromUtc = DateTimeHelper.ToUtc(dateFrom.Value);
                query = query.Where(v => v.ScheduledDateTime >= dateFromUtc);
            }

            if (dateTo.HasValue)
            {
                var dateToUtc = DateTimeHelper.ToUtc(dateTo.Value).AddDays(1);
                query = query.Where(v => v.ScheduledDateTime < dateToUtc);
            }

            if (brigadeId.HasValue)
                query = query.Where(v => v.MobileBrigadeId == brigadeId.Value);

            var visits = await query.ToListAsync();

            var totalVisits = visits.Count;
            var completedVisits = visits.Count(v => v.Status == MobileVisitStatus.Completed);
            var cancelledVisits = visits.Count(v => v.Status == MobileVisitStatus.Cancelled);
            var totalDistance = visits.Where(v => v.DistanceKm.HasValue).Sum(v => v.DistanceKm!.Value);
            var totalDuration = visits.Where(v => v.ActualDurationMinutes.HasValue).Sum(v => v.ActualDurationMinutes!.Value);
            
            var completedWithDuration = visits.Where(v => v.ActualDurationMinutes.HasValue).ToList();
            var averageDuration = completedWithDuration.Any()
                ? completedWithDuration.Average(v => v.ActualDurationMinutes!.Value)
                : 0;

            // Статистика по дням - преобразуем даты в UTC
            var visitsByDay = visits
                .GroupBy(v =>
                {
                    var utcDate = DateTimeHelper.ToUtc(v.ScheduledDateTime);
                    return DateTimeHelper.GetDateUtc(utcDate);
                })
                .Select(g => new
                {
                    Date = g.Key,
                    Count = g.Count(),
                    Completed = g.Count(v => v.Status == MobileVisitStatus.Completed),
                    TotalDistance = g.Where(v => v.DistanceKm.HasValue).Sum(v => v.DistanceKm!.Value)
                })
                .OrderBy(x => x.Date)
                .ToList();

            // Статистика по бригадам
            var statisticsByBrigade = visits
                .GroupBy(v => new { v.MobileBrigadeId, BrigadeName = v.MobileBrigade.Name })
                .Select(g => new
                {
                    BrigadeId = g.Key.MobileBrigadeId,
                    BrigadeName = g.Key.BrigadeName,
                    TotalVisits = g.Count(),
                    CompletedVisits = g.Count(v => v.Status == MobileVisitStatus.Completed),
                    TotalDistance = g.Where(v => v.DistanceKm.HasValue).Sum(v => v.DistanceKm!.Value),
                    AverageDuration = g.Where(v => v.ActualDurationMinutes.HasValue).Any()
                        ? g.Where(v => v.ActualDurationMinutes.HasValue).Average(v => v.ActualDurationMinutes!.Value)
                        : 0
                })
                .ToList();

            return Ok(new
            {
                TotalVisits = totalVisits,
                CompletedVisits = completedVisits,
                CancelledVisits = cancelledVisits,
                CompletionRate = totalVisits > 0 ? (double)completedVisits / totalVisits * 100 : 0,
                TotalDistanceKm = Math.Round(totalDistance, 2),
                TotalDurationMinutes = totalDuration,
                AverageDurationMinutes = Math.Round(averageDuration, 1),
                VisitsByDay = visitsByDay,
                StatisticsByBrigade = statisticsByBrigade
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при получении статистики выездов. DateFrom={DateFrom}, DateTo={DateTo}, BrigadeId={BrigadeId}", 
                dateFrom, dateTo, brigadeId);
            // Возвращаем пустую статистику вместо 500, чтобы не ломать UI, пока БД не готова
            return Ok(new
            {
                TotalVisits = 0,
                CompletedVisits = 0,
                CancelledVisits = 0,
                CompletionRate = 0,
                TotalDistanceKm = 0,
                TotalDurationMinutes = 0,
                AverageDurationMinutes = 0,
                VisitsByDay = Array.Empty<object>(),
                StatisticsByBrigade = Array.Empty<object>()
            });
        }
    }

    /// <summary>
    /// Статистика эффективности бригад
    /// </summary>
    [HttpGet("brigades/efficiency")]
    public async Task<IActionResult> GetBrigadesEfficiency(
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo)
    {
        try
        {
            var query = _context.MobileVisits
                .Where(v => !v.IsDeleted && v.Status == MobileVisitStatus.Completed)
                .Include(v => v.MobileBrigade)
                .AsQueryable();

            if (dateFrom.HasValue)
            {
                var dateFromUtc = DateTimeHelper.ToUtc(dateFrom.Value);
                query = query.Where(v => v.ScheduledDateTime >= dateFromUtc);
            }

            if (dateTo.HasValue)
            {
                var dateToUtc = DateTimeHelper.ToUtc(dateTo.Value).AddDays(1);
                query = query.Where(v => v.ScheduledDateTime < dateToUtc);
            }

            var visits = await query.ToListAsync();

            var efficiency = visits
                .GroupBy(v => new { v.MobileBrigadeId, BrigadeName = v.MobileBrigade.Name })
                .Select(g =>
                {
                    var visitDates = g.Select(v =>
                    {
                        var utcDate = DateTimeHelper.ToUtc(v.ScheduledDateTime);
                        return DateTimeHelper.GetDateUtc(utcDate);
                    }).Distinct().ToList();
                    var daysCount = visitDates.Count;
                    
                    return new
                    {
                        BrigadeId = g.Key.MobileBrigadeId,
                        BrigadeName = g.Key.BrigadeName,
                        TotalVisits = g.Count(),
                        TotalDistance = g.Where(v => v.DistanceKm.HasValue).Sum(v => v.DistanceKm!.Value),
                        TotalDuration = g.Where(v => v.ActualDurationMinutes.HasValue).Sum(v => v.ActualDurationMinutes!.Value),
                        AverageVisitsPerDay = daysCount > 0 ? (double)g.Count() / daysCount : 0,
                        EfficiencyScore = CalculateEfficiencyScore(
                            g.Count(),
                            g.Where(v => v.DistanceKm.HasValue).Sum(v => v.DistanceKm!.Value),
                            g.Where(v => v.ActualDurationMinutes.HasValue).Sum(v => v.ActualDurationMinutes!.Value))
                    };
                })
                .OrderByDescending(x => x.EfficiencyScore)
                .ToList();

            return Ok(efficiency);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при получении статистики эффективности. DateFrom={DateFrom}, DateTo={DateTo}", 
                dateFrom, dateTo);
            // Возвращаем пустой список вместо 500
            return Ok(Array.Empty<object>());
        }
    }

    /// <summary>
    /// Статистика по услугам, оказанным во время визитов
    /// </summary>
    [HttpGet("services")]
    public async Task<IActionResult> GetServicesStatistics(
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo)
    {
        try
        {
            var query = _context.VisitServices
                .Where(vs => !vs.IsDeleted)
                .Include(vs => vs.Service)
                .Include(vs => vs.Visit)
                .AsQueryable();

            if (dateFrom.HasValue)
            {
                var dateFromUtc = DateTimeHelper.ToUtc(dateFrom.Value);
                query = query.Where(vs => vs.Visit != null && vs.Visit.ScheduledDateTime >= dateFromUtc);
            }

            if (dateTo.HasValue)
            {
                var dateToUtc = DateTimeHelper.ToUtc(dateTo.Value).AddDays(1);
                query = query.Where(vs => vs.Visit != null && vs.Visit.ScheduledDateTime < dateToUtc);
            }

            var services = await query.ToListAsync();

            var statistics = services
                .GroupBy(vs => new { vs.ServiceId, ServiceName = vs.Service.Name })
                .Select(g => new
                {
                    ServiceId = g.Key.ServiceId,
                    ServiceName = g.Key.ServiceName,
                    Count = g.Count(),
                    TotalDuration = g.Sum(vs => vs.DurationMinutes),
                    AverageDuration = g.Average(vs => vs.DurationMinutes)
                })
                .OrderByDescending(x => x.Count)
                .ToList();

            return Ok(statistics);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при получении статистики услуг. DateFrom={DateFrom}, DateTo={DateTo}", 
                dateFrom, dateTo);
            // Возвращаем пустой список вместо 500
            return Ok(Array.Empty<object>());
        }
    }

    /// <summary>
    /// Статистика затрат
    /// </summary>
    [HttpGet("costs")]
    public async Task<IActionResult> GetCostsStatistics(
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo)
    {
        try
        {
            var query = _context.MobileVisits
                .Where(v => !v.IsDeleted && v.Status == MobileVisitStatus.Completed)
                .AsQueryable();

            if (dateFrom.HasValue)
            {
                var dateFromUtc = DateTimeHelper.ToUtc(dateFrom.Value);
                query = query.Where(v => v.ScheduledDateTime >= dateFromUtc);
            }

            if (dateTo.HasValue)
            {
                var dateToUtc = DateTimeHelper.ToUtc(dateTo.Value).AddDays(1);
                query = query.Where(v => v.ScheduledDateTime < dateToUtc);
            }

            var visits = await query.ToListAsync();

            // Расчет затрат на топливо (примерно 15 рублей за километр)
            var totalDistance = visits.Where(v => v.DistanceKm.HasValue).Sum(v => v.DistanceKm!.Value);
            var fuelCost = totalDistance * 15;

            // Затраты на время персонала (примерно 500 рублей в час)
            var totalDurationHours = visits.Where(v => v.ActualDurationMinutes.HasValue)
                .Sum(v => v.ActualDurationMinutes!.Value) / 60.0;
            var personnelCost = totalDurationHours * 500;

            var totalCost = fuelCost + personnelCost;

            return Ok(new
            {
                TotalDistanceKm = Math.Round(totalDistance, 2),
                FuelCost = Math.Round(fuelCost, 2),
                PersonnelCost = Math.Round(personnelCost, 2),
                TotalCost = Math.Round(totalCost, 2),
                CostPerVisit = visits.Count > 0 ? Math.Round(totalCost / visits.Count, 2) : 0
            });
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Ошибка при получении статистики затрат. DateFrom={DateFrom}, DateTo={DateTo}", 
                dateFrom, dateTo);
            // Возвращаем нулевые значения вместо 500
            return Ok(new
            {
                TotalDistanceKm = 0,
                FuelCost = 0,
                PersonnelCost = 0,
                TotalCost = 0,
                CostPerVisit = 0
            });
        }
    }

    private double CalculateEfficiencyScore(int visitsCount, double totalDistance, int totalDuration)
    {
        if (visitsCount == 0 || totalDistance == 0 || totalDuration == 0)
            return 0;

        // Оценка эффективности: больше визитов при меньшем расстоянии и времени = выше эффективность
        var visitsPerKm = visitsCount / totalDistance;
        var visitsPerHour = visitsCount / (totalDuration / 60.0);
        
        // Нормализация к шкале 0-1 (произвольно выбранные веса)
        var normalizedScore = Math.Min(1.0, (visitsPerKm * 0.1 + visitsPerHour * 0.01) / 2);
        return normalizedScore;
    }
}
