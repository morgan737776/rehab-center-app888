using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с диагнозами в рамках Encounter
/// </summary>
[ApiController]
[Route("api/clinical/[controller]")]
[Authorize]
public class EncounterDiagnosesController : ControllerBase
{
    private readonly IEncounterDiagnosisService _diagnosisService;
    private readonly ILogger<EncounterDiagnosesController> _logger;

    public EncounterDiagnosesController(
        IEncounterDiagnosisService diagnosisService,
        ILogger<EncounterDiagnosesController> logger)
    {
        _diagnosisService = diagnosisService;
        _logger = logger;
    }

    /// <summary>
    /// Создать диагноз для случая обслуживания
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(EncounterDiagnosisDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create([FromBody] CreateEncounterDiagnosisDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var diagnosis = await _diagnosisService.CreateAsync(dto, userId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = diagnosis.Id }, diagnosis);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to create encounter diagnosis");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating encounter diagnosis");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить диагноз по ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(EncounterDiagnosisDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var diagnosis = await _diagnosisService.GetByIdAsync(id, cancellationToken);
        if (diagnosis == null)
            return NotFound(new { error = $"EncounterDiagnosis with ID {id} not found" });

        return Ok(diagnosis);
    }

    /// <summary>
    /// Получить все диагнозы для случая обслуживания
    /// </summary>
    [HttpGet("encounter/{encounterId}")]
    [ProducesResponseType(typeof(IEnumerable<EncounterDiagnosisDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByEncounterId(Guid encounterId, CancellationToken cancellationToken)
    {
        var diagnoses = await _diagnosisService.GetByEncounterIdAsync(encounterId, cancellationToken);
        return Ok(diagnoses);
    }

    /// <summary>
    /// Обновить диагноз
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(EncounterDiagnosisDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEncounterDiagnosisDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var diagnosis = await _diagnosisService.UpdateAsync(id, dto, userId, cancellationToken);
            return Ok(diagnosis);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to update encounter diagnosis {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating encounter diagnosis {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Удалить диагноз
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _diagnosisService.DeleteAsync(id, userId, cancellationToken);
            return Ok(new { success = result, message = "Diagnosis deleted successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to delete encounter diagnosis {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting encounter diagnosis {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Установить основной диагноз
    /// </summary>
    [HttpPost("{id}/set-primary")]
    [ProducesResponseType(typeof(EncounterDiagnosisDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SetPrimary(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var diagnosis = await _diagnosisService.SetPrimaryAsync(id, userId, cancellationToken);
            return Ok(diagnosis);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to set primary encounter diagnosis {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting primary encounter diagnosis {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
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

