using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы со шкалами реабилитации
/// V4.0: Structured Data Capture
/// </summary>
[ApiController]
[Route("api/clinical/scales")]
[Authorize]
public class ScalesController : ControllerBase
{
    private readonly IScalesService _scalesService;
    private readonly ILogger<ScalesController> _logger;

    public ScalesController(
        IScalesService scalesService,
        ILogger<ScalesController> logger)
    {
        _scalesService = scalesService;
        _logger = logger;
    }

    /// <summary>
    /// Рассчитать балл по шкале
    /// </summary>
    [HttpPost("calculate")]
    [ProducesResponseType(typeof(ScaleScoreResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> CalculateScore(
        [FromBody] CalculateScoreRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _scalesService.CalculateScoreAsync(
                request.ScaleType,
                request.Answers,
                cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid scale type: {ScaleType}", request.ScaleType);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating scale score");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Сохранить оценку по шкале
    /// </summary>
    [HttpPost("assessment/{encounterId}")]
    [ProducesResponseType(typeof(RehabScaleAssessmentDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveAssessment(
        Guid encounterId,
        [FromBody] SaveAssessmentRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var assessorId = Guid.NewGuid(); // TODO: Получить из текущего пользователя

            var assessment = await _scalesService.SaveAssessmentAsync(
                encounterId,
                request.ScaleType,
                request.Answers,
                assessorId,
                request.AssessmentDate,
                request.Comments,
                cancellationToken);

            return Ok(assessment);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving assessment");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить историю оценок по шкале для пациента
    /// </summary>
    [HttpGet("patient/{patientId}")]
    [ProducesResponseType(typeof(List<RehabScaleAssessmentDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAssessmentHistory(
        Guid patientId,
        [FromQuery] string? scaleType = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var history = await _scalesService.GetAssessmentHistoryAsync(
                patientId,
                scaleType,
                startDate,
                endDate,
                cancellationToken);

            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting assessment history");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить последнюю оценку по шкале для Encounter
    /// </summary>
    [HttpGet("encounter/{encounterId}/{scaleType}")]
    [ProducesResponseType(typeof(RehabScaleAssessmentDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLatestAssessment(
        Guid encounterId,
        string scaleType,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var assessment = await _scalesService.GetLatestAssessmentAsync(
                encounterId,
                scaleType,
                cancellationToken);

            if (assessment == null)
                return NotFound(new { error = "Assessment not found" });

            return Ok(assessment);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting latest assessment");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }
}

/// <summary>
/// Запрос на расчет балла
/// </summary>
public class CalculateScoreRequest
{
    public string ScaleType { get; set; } = string.Empty;
    public Dictionary<string, object> Answers { get; set; } = new();
}

/// <summary>
/// Запрос на сохранение оценки
/// </summary>
public class SaveAssessmentRequest
{
    public string ScaleType { get; set; } = string.Empty;
    public Dictionary<string, object> Answers { get; set; } = new();
    public DateTime? AssessmentDate { get; set; }
    public string? Comments { get; set; }
}







