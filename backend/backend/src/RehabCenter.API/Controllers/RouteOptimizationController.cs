using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Core.Entities;
using RehabCenter.API.Services;
using RehabCenter.API.Helpers;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/route-optimization")]
[Authorize]
public class RouteOptimizationController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly IRouteOptimizationService _optimizationService;
    private readonly ISignalRService? _signalRService;

    public RouteOptimizationController(
        RehabCenterDbContext context,
        IRouteOptimizationService optimizationService,
        ISignalRService? signalRService = null)
    {
        _context = context;
        _optimizationService = optimizationService;
        _signalRService = signalRService;
    }

    [HttpPost("brigade/{brigadeId}/optimize")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> OptimizeRoute(Guid brigadeId, [FromBody] OptimizeRouteDto dto)
    {
        try
        {
            var optimization = await _optimizationService.OptimizeRouteAsync(
                brigadeId,
                dto.ScheduledDate,
                dto.VisitIds
            );

            // Отправляем уведомление через SignalR
            if (_signalRService != null)
            {
                await _signalRService.RouteOptimizedAsync(brigadeId.ToString(), optimization.Id.ToString());
            }

            return Ok(new
            {
                optimization.Id,
                optimization.TotalDistanceKm,
                optimization.TotalDurationMinutes,
                optimization.EstimatedCost,
                optimization.VisitsCount,
                optimization.Status,
                optimization.EfficiencyScore
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("brigade/{brigadeId}/optimize-day")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> OptimizeRouteForDay(Guid brigadeId, [FromQuery] DateTime date)
    {
        try
        {
            var optimization = await _optimizationService.OptimizeRouteForDayAsync(brigadeId, date);

            if (optimization == null)
                return NotFound(new { message = "Не найдены визиты для оптимизации на указанную дату" });

            // Отправляем уведомление через SignalR
            if (_signalRService != null)
            {
                await _signalRService.RouteOptimizedAsync(brigadeId.ToString(), optimization.Id.ToString());
            }

            return Ok(new
            {
                optimization.Id,
                optimization.TotalDistanceKm,
                optimization.TotalDurationMinutes,
                optimization.EstimatedCost,
                optimization.VisitsCount,
                optimization.Status,
                optimization.EfficiencyScore
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("brigade/{brigadeId}")]
    public async Task<IActionResult> GetOptimizations(Guid brigadeId, [FromQuery] DateTime? dateFrom, [FromQuery] DateTime? dateTo)
    {
        try
        {
            var query = _context.RouteOptimizations
                .Where(ro => ro.MobileBrigadeId == brigadeId && !ro.IsDeleted)
                .OrderByDescending(ro => ro.OptimizationDate)
                .AsQueryable();

            if (dateFrom.HasValue)
            {
                var dateFromUtc = DateTimeHelper.ToUtc(dateFrom.Value);
                query = query.Where(ro => ro.ScheduledDate >= dateFromUtc);
            }

            if (dateTo.HasValue)
            {
                var dateToUtc = DateTimeHelper.ToUtc(dateTo.Value);
                query = query.Where(ro => ro.ScheduledDate <= dateToUtc);
            }

            var optimizations = await query.ToListAsync();

            var result = optimizations.Select(ro => new
            {
                ro.Id,
                OptimizationDate = DateTimeHelper.ToUtc(ro.OptimizationDate),
                ScheduledDate = DateTimeHelper.ToUtc(ro.ScheduledDate),
                ro.TotalDistanceKm,
                ro.TotalDurationMinutes,
                ro.EstimatedCost,
                ro.Status,
                ro.AlgorithmUsed,
                ro.EfficiencyScore,
                ro.VisitsCount,
                ro.OptimizedVisitsCount
            });

            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении оптимизаций", error = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetOptimization(Guid id)
    {
        try
        {
            var optimization = await _context.RouteOptimizations
                .FirstOrDefaultAsync(ro => ro.Id == id && !ro.IsDeleted);

            if (optimization == null)
                return NotFound(new { message = "Оптимизация не найдена" });

            // Парсим JSON для возврата структурированных данных
            var visitIds = new List<Guid>();
            var routePoints = new List<object>();

            if (!string.IsNullOrEmpty(optimization.VisitIdsJson))
            {
                try
                {
                    visitIds = System.Text.Json.JsonSerializer.Deserialize<List<Guid>>(optimization.VisitIdsJson) ?? new List<Guid>();
                }
                catch { }
            }

            if (!string.IsNullOrEmpty(optimization.OptimizedRouteJson))
            {
                try
                {
                    routePoints = System.Text.Json.JsonSerializer.Deserialize<List<object>>(optimization.OptimizedRouteJson) ?? new List<object>();
                }
                catch { }
            }

            return Ok(new
            {
                optimization.Id,
                OptimizationDate = DateTimeHelper.ToUtc(optimization.OptimizationDate),
                ScheduledDate = DateTimeHelper.ToUtc(optimization.ScheduledDate),
                optimization.TotalDistanceKm,
                optimization.TotalDurationMinutes,
                optimization.EstimatedCost,
                optimization.Status,
                optimization.AlgorithmUsed,
                optimization.EfficiencyScore,
                optimization.VisitsCount,
                optimization.OptimizedVisitsCount,
                VisitIds = visitIds,
                OptimizedRoute = routePoints
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Ошибка при получении оптимизации", error = ex.Message });
        }
    }

    [HttpPost("{id}/apply")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> ApplyOptimization(Guid id)
    {
        var optimization = await _context.RouteOptimizations
            .Include(ro => ro.MobileBrigade)
            .FirstOrDefaultAsync(ro => ro.Id == id && !ro.IsDeleted);

        if (optimization == null)
            return NotFound();

        if (optimization.Status != RouteOptimizationStatus.Optimized)
            return BadRequest(new { message = "Оптимизация не может быть применена в текущем статусе" });

        // Парсим список визитов
        List<Guid> visitIds = new List<Guid>();
        if (!string.IsNullOrEmpty(optimization.VisitIdsJson))
        {
            try
            {
                visitIds = System.Text.Json.JsonSerializer.Deserialize<List<Guid>>(optimization.VisitIdsJson) ?? new List<Guid>();
            }
            catch
            {
                return BadRequest(new { message = "Ошибка при парсинге списка визитов" });
            }
        }

        // Обновляем порядок визитов согласно оптимизированному маршруту
        var routePoints = new List<object>();
        if (!string.IsNullOrEmpty(optimization.OptimizedRouteJson))
        {
            try
            {
                routePoints = System.Text.Json.JsonSerializer.Deserialize<List<object>>(optimization.OptimizedRouteJson) ?? new List<object>();
            }
            catch { }
        }

        // Здесь можно добавить логику обновления порядка визитов в базе данных
        // Например, сохранение порядка в отдельной таблице или обновление ScheduledDateTime

        optimization.Status = RouteOptimizationStatus.Applied;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Оптимизация применена", OptimizationId = id });
    }
}

public class OptimizeRouteDto
{
    public DateTime ScheduledDate { get; set; }
    public List<Guid> VisitIds { get; set; } = new List<Guid>();
}

