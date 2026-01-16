using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для генерации выписного эпикриза
/// V4.0: Auto-Summary - автоматическая генерация
/// </summary>
[ApiController]
[Route("api/clinical/discharge-summary")]
[Authorize]
public class DischargeSummaryController : ControllerBase
{
    private readonly IReportGenerationService _reportService;
    private readonly ILogger<DischargeSummaryController> _logger;

    public DischargeSummaryController(
        IReportGenerationService reportService,
        ILogger<DischargeSummaryController> logger)
    {
        _reportService = reportService;
        _logger = logger;
    }

    /// <summary>
    /// Сгенерировать выписной эпикриз для Encounter
    /// </summary>
    [HttpPost("generate/{encounterId}")]
    [ProducesResponseType(typeof(DischargeSummaryDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GenerateDischargeSummary(
        Guid encounterId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var summary = await _reportService.GenerateDischargeSummaryAsync(
                encounterId,
                cancellationToken);

            return Ok(summary);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid Encounter ID: {EncounterId}", encounterId);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating discharge summary");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }
}







