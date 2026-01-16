using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для мониторинга системы
/// V3.0: Метрики и алерты
/// </summary>
[ApiController]
[Route("api/monitoring")]
[Authorize(Roles = "Admin")]
public class MonitoringController : ControllerBase
{
    private readonly IMonitoringService _monitoringService;
    private readonly ILogger<MonitoringController> _logger;

    public MonitoringController(
        IMonitoringService monitoringService,
        ILogger<MonitoringController> logger)
    {
        _monitoringService = monitoringService;
        _logger = logger;
    }

    /// <summary>
    /// Получить метрики мониторинга
    /// </summary>
    [HttpGet("metrics")]
    [ProducesResponseType(typeof(MonitoringMetricsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMetrics(CancellationToken cancellationToken)
    {
        var metrics = await _monitoringService.GetMetricsAsync(cancellationToken);
        return Ok(metrics);
    }

    /// <summary>
    /// Проверить алерты Break-Glass Access
    /// </summary>
    [HttpPost("alerts/break-glass/check")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckBreakGlassAlerts(CancellationToken cancellationToken)
    {
        await _monitoringService.CheckBreakGlassAccessAlertsAsync(cancellationToken);
        return Ok(new { message = "Break-Glass Access alerts checked" });
    }

    /// <summary>
    /// Проверить алерты QualityIncidents
    /// </summary>
    [HttpPost("alerts/quality-incidents/check")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> CheckQualityIncidentAlerts(CancellationToken cancellationToken)
    {
        await _monitoringService.CheckQualityIncidentAlertsAsync(cancellationToken);
        return Ok(new { message = "QualityIncident alerts checked" });
    }
}







