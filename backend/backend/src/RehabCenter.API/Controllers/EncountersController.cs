using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Enums;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы со случаями обслуживания (Encounter)
/// </summary>
[ApiController]
[Route("api/clinical/[controller]")]
[Authorize]
public class EncountersController : ControllerBase
{
    private readonly IEncounterService _encounterService;
    private readonly ILogger<EncountersController> _logger;

    public EncountersController(
        IEncounterService encounterService,
        ILogger<EncountersController> logger)
    {
        _encounterService = encounterService;
        _logger = logger;
    }

    /// <summary>
    /// Создать новый случай обслуживания
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(EncounterDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create([FromBody] CreateEncounterDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var encounter = await _encounterService.CreateAsync(dto, userId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = encounter.Id }, encounter);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to create encounter");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating encounter");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить случай обслуживания по ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(EncounterDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var encounter = await _encounterService.GetByIdAsync(id, cancellationToken);
        if (encounter == null)
            return NotFound(new { error = $"Encounter with ID {id} not found" });

        return Ok(encounter);
    }

    /// <summary>
    /// Получить все случаи обслуживания для пациента
    /// </summary>
    [HttpGet("patient/{patientId}")]
    [ProducesResponseType(typeof(IEnumerable<EncounterDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByPatientId(Guid patientId, CancellationToken cancellationToken)
    {
        var encounters = await _encounterService.GetByPatientIdAsync(patientId, cancellationToken);
        return Ok(encounters);
    }

    /// <summary>
    /// Получить все случаи обслуживания (с опциональными фильтрами)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<EncounterDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? staffId = null,
        [FromQuery] EncounterStatus? status = null,
        [FromQuery] int? limit = null,
        CancellationToken cancellationToken = default)
    {
        var encounters = await _encounterService.GetAllAsync(staffId, status, limit, cancellationToken);
        return Ok(encounters);
    }

    /// <summary>
    /// Получить активные случаи обслуживания для врача
    /// </summary>
    [HttpGet("staff/{staffId}/active")]
    [ProducesResponseType(typeof(IEnumerable<EncounterDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetActiveByStaffId(Guid staffId, CancellationToken cancellationToken)
    {
        var encounters = await _encounterService.GetActiveByStaffIdAsync(staffId, cancellationToken);
        return Ok(encounters);
    }

    /// <summary>
    /// Обновить случай обслуживания
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(EncounterDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEncounterDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var encounter = await _encounterService.UpdateAsync(id, dto, userId, cancellationToken);
            return Ok(encounter);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to update encounter {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating encounter {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Начать случай обслуживания (статус -> InProgress)
    /// </summary>
    [HttpPost("{id}/start")]
    [ProducesResponseType(typeof(EncounterDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Start(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var encounter = await _encounterService.StartAsync(id, userId, cancellationToken);
            return Ok(encounter);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to start encounter {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error starting encounter {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Завершить случай обслуживания (статус -> Completed)
    /// </summary>
    [HttpPost("{id}/complete")]
    [ProducesResponseType(typeof(EncounterDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Complete(Guid id, [FromQuery] DateTime? endTime, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var encounter = await _encounterService.CompleteAsync(id, endTime, userId, cancellationToken);
            return Ok(encounter);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to complete encounter {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error completing encounter {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Подписать случай обслуживания (статус -> Signed)
    /// </summary>
    [HttpPost("{id}/sign")]
    [ProducesResponseType(typeof(EncounterDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Sign(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var encounter = await _encounterService.SignAsync(id, userId, cancellationToken);
            return Ok(encounter);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to sign encounter {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error signing encounter {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Отменить случай обслуживания
    /// </summary>
    [HttpPost("{id}/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] string reason, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var result = await _encounterService.CancelAsync(id, reason, userId, cancellationToken);
            return Ok(new { success = result, message = "Encounter cancelled successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to cancel encounter {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling encounter {Id}", id);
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

