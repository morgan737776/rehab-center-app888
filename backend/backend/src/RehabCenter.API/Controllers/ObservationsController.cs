using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с клиническими наблюдениями
/// V4.0: Structured Data Capture
/// </summary>
[ApiController]
[Route("api/clinical/observations")]
[Authorize]
public class ObservationsController : ControllerBase
{
    private readonly IObservationsService _observationsService;
    private readonly ILogger<ObservationsController> _logger;

    public ObservationsController(
        IObservationsService observationsService,
        ILogger<ObservationsController> logger)
    {
        _observationsService = observationsService;
        _logger = logger;
    }

    /// <summary>
    /// Записать витальные показатели
    /// </summary>
    [HttpPost("vitals/{encounterId}")]
    [ProducesResponseType(typeof(ClinicalObservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RecordVitals(
        Guid encounterId,
        [FromBody] VitalsDto vitals,
        CancellationToken cancellationToken)
    {
        try
        {
            // TODO: Получить StaffId из текущего пользователя
            var staffId = Guid.NewGuid(); // Временная заглушка

            var observation = await _observationsService.RecordVitalsAsync(
                encounterId,
                vitals,
                staffId,
                cancellationToken);

            return Ok(observation);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid request to record vitals");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording vitals");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить историю витальных показателей для пациента
    /// </summary>
    [HttpGet("vitals/patient/{patientId}")]
    [ProducesResponseType(typeof(List<ClinicalObservationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVitalsHistory(
        Guid patientId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var history = await _observationsService.GetVitalsHistoryAsync(
                patientId,
                startDate,
                endDate,
                cancellationToken);

            return Ok(history);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting vitals history");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Записать лабораторный результат
    /// </summary>
    [HttpPost("lab/{encounterId}")]
    [ProducesResponseType(typeof(ClinicalObservationDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> RecordLabResult(
        Guid encounterId,
        [FromBody] LabResultDto labResult,
        CancellationToken cancellationToken)
    {
        try
        {
            var staffId = Guid.NewGuid(); // TODO: Получить из текущего пользователя

            var observation = await _observationsService.RecordLabResultAsync(
                encounterId,
                labResult,
                staffId,
                cancellationToken);

            return Ok(observation);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording lab result");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить наблюдения для Encounter
    /// </summary>
    [HttpGet("encounter/{encounterId}")]
    [ProducesResponseType(typeof(List<ClinicalObservationDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetObservationsByEncounter(
        Guid encounterId,
        [FromQuery] string? category = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var observations = await _observationsService.GetObservationsByEncounterAsync(
                encounterId,
                category,
                cancellationToken);

            return Ok(observations);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting observations");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }
}







