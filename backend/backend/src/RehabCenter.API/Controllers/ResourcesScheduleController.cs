using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RehabCenter.Application.DTOs.Schedule;
using RehabCenter.Application.Services;
using RehabCenter.Core.Enums;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для ресурс-ориентированного расписания
/// </summary>
[ApiController]
[Route("api/resources-schedule")]
[ApiVersion("1.0")]
// [Authorize] // Временно отключено для диагностики
public class ResourcesScheduleController : ControllerBase
{
    private readonly IResourceAllocationService _resourceAllocationService;
    private readonly ILogger<ResourcesScheduleController> _logger;

    public ResourcesScheduleController(
        IResourceAllocationService resourceAllocationService,
        ILogger<ResourcesScheduleController> logger)
    {
        _resourceAllocationService = resourceAllocationService;
        _logger = logger;
    }

    /// <summary>
    /// Получить календарь ресурсов на указанную дату
    /// </summary>
    [HttpGet("calendar")]
    public async Task<IActionResult> GetResourceCalendar(
        [FromQuery] DateTime date,
        [FromQuery] string? resourceTypes)
    {
        try
        {
            List<ResourceType>? types = null;
            if (!string.IsNullOrEmpty(resourceTypes))
            {
                types = resourceTypes.Split(',')
                    .Select(t => int.TryParse(t.Trim(), out var intValue) && Enum.IsDefined(typeof(ResourceType), intValue) 
                        ? (ResourceType)intValue 
                        : (ResourceType?)null)
                    .Where(t => t.HasValue)
                    .Select(t => t!.Value)
                    .ToList();
            }
            
            var calendar = await _resourceAllocationService.GetResourceCalendarAsync(date, types);
            return Ok(calendar);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении календаря ресурсов");
            return StatusCode(500, new { message = "Ошибка при получении календаря ресурсов" });
        }
    }

    /// <summary>
    /// Получить расписание конкретного ресурса
    /// </summary>
    [HttpGet("resource/{resourceId}")]
    public async Task<IActionResult> GetResourceSchedule(
        Guid resourceId,
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate)
    {
        try
        {
            var schedule = await _resourceAllocationService.GetResourceScheduleAsync(resourceId, startDate, endDate);
            return Ok(schedule);
        }
        catch (ArgumentException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении расписания ресурса {ResourceId}", resourceId);
            return StatusCode(500, new { message = "Ошибка при получении расписания ресурса" });
        }
    }

    /// <summary>
    /// Проверить доступность ресурсов
    /// </summary>
    [HttpPost("check-availability")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> CheckResourceAvailability([FromBody] CheckResourceAvailabilityRequestDto request)
    {
        try
        {
            var result = await _resourceAllocationService.CheckResourceAvailabilityAsync(request);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке доступности ресурсов");
            return StatusCode(500, new { message = "Ошибка при проверке доступности ресурсов" });
        }
    }

    /// <summary>
    /// Оптимизировать назначение ресурсов
    /// </summary>
    [HttpPost("optimize-allocation")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> OptimizeResourceAllocation([FromBody] ResourceAllocationRequestDto request)
    {
        try
        {
            var result = await _resourceAllocationService.OptimizeResourceAllocationAsync(request);
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при оптимизации назначения ресурсов");
            return StatusCode(500, new { message = "Ошибка при оптимизации назначения ресурсов" });
        }
    }

    /// <summary>
    /// Найти альтернативные ресурсы
    /// </summary>
    [HttpGet("alternatives")]
    [Authorize(Policy = "RegistrarOrAbove")]
    public async Task<IActionResult> FindAlternativeResources(
        [FromQuery] Guid serviceId,
        [FromQuery] DateTime dateTime,
        [FromQuery] List<Guid>? excludedResourceIds)
    {
        try
        {
            var alternatives = await _resourceAllocationService.FindAlternativeResourcesAsync(
                serviceId,
                dateTime,
                excludedResourceIds ?? new List<Guid>());
            return Ok(alternatives);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при поиске альтернативных ресурсов");
            return StatusCode(500, new { message = "Ошибка при поиске альтернативных ресурсов" });
        }
    }

    /// <summary>
    /// Получить статистику загрузки ресурса
    /// </summary>
    [HttpGet("resource/{resourceId}/statistics")]
    public async Task<IActionResult> GetResourceLoadStatistics(
        Guid resourceId,
        [FromQuery] DateTime date)
    {
        try
        {
            var statistics = await _resourceAllocationService.GetResourceLoadStatisticsAsync(resourceId, date);
            return Ok(statistics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении статистики ресурса {ResourceId}", resourceId);
            return StatusCode(500, new { message = "Ошибка при получении статистики ресурса" });
        }
    }
}

