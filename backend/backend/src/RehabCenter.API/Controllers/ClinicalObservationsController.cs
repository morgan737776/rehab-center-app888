using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с клиническими наблюдениями (жизненные показатели)
/// ⭐ РЕЖИМ ОБХОД (Ward Round Mode v4.1)
/// </summary>
[ApiController]
[Route("api/clinical/observations")]
[Authorize]
public class ClinicalObservationsController : ControllerBase
{
    private readonly IClinicalObservationService _observationService;
    private readonly ILogger<ClinicalObservationsController> _logger;

    public ClinicalObservationsController(
        IClinicalObservationService observationService,
        ILogger<ClinicalObservationsController> logger)
    {
        _observationService = observationService;
        _logger = logger;
    }

    /// <summary>
    /// Создать клиническое наблюдение
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ClinicalObservationDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateObservation(
        [FromBody] CreateClinicalObservationDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var observation = await _observationService.CreateAsync(dto, currentUserId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = observation.Id }, observation);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating clinical observation");
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Получить наблюдение по ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ClinicalObservationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var observation = await _observationService.GetByIdAsync(id, cancellationToken);
            if (observation == null)
                return NotFound(new { error = $"Observation with ID {id} not found" });

            return Ok(observation);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting observation {Id}", id);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Получить наблюдения пациента
    /// </summary>
    [HttpGet("patient/{patientId}")]
    [ProducesResponseType(typeof(List<ClinicalObservationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByPatientId(
        Guid patientId,
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] string? observationType,
        CancellationToken cancellationToken)
    {
        try
        {
            var observations = await _observationService.GetByPatientIdAsync(
                patientId,
                startDate,
                endDate,
                observationType,
                cancellationToken);

            return Ok(observations);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting observations for patient {PatientId}", patientId);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (Guid.TryParse(userIdClaim, out var userId))
            return userId;

        throw new UnauthorizedAccessException("User ID not found in token");
    }
}

