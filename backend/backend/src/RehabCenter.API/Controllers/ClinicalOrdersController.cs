using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с клиническими назначениями (CPOE)
/// </summary>
[ApiController]
[Route("api/clinical/[controller]")]
[Authorize]
public class ClinicalOrdersController : ControllerBase
{
    private readonly IClinicalOrderService _orderService;
    private readonly ILogger<ClinicalOrdersController> _logger;

    public ClinicalOrdersController(
        IClinicalOrderService orderService,
        ILogger<ClinicalOrdersController> logger)
    {
        _orderService = orderService;
        _logger = logger;
    }

    /// <summary>
    /// Создать новое клиническое назначение
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ClinicalOrderDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create([FromBody] CreateClinicalOrderDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var order = await _orderService.CreateAsync(dto, userId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to create clinical order");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating clinical order");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить клиническое назначение по ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ClinicalOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var order = await _orderService.GetByIdAsync(id, cancellationToken);
        if (order == null)
            return NotFound(new { error = $"ClinicalOrder with ID {id} not found" });

        return Ok(order);
    }

    /// <summary>
    /// Получить все назначения для случая обслуживания
    /// </summary>
    [HttpGet("encounter/{encounterId}")]
    [ProducesResponseType(typeof(IEnumerable<ClinicalOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByEncounterId(Guid encounterId, CancellationToken cancellationToken)
    {
        var orders = await _orderService.GetByEncounterIdAsync(encounterId, cancellationToken);
        return Ok(orders);
    }

    /// <summary>
    /// Получить активные назначения для пациента
    /// </summary>
    [HttpGet("patient/{patientId}/active")]
    [ProducesResponseType(typeof(IEnumerable<ClinicalOrderDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetActiveByPatientId(Guid patientId, CancellationToken cancellationToken)
    {
        var orders = await _orderService.GetActiveByPatientIdAsync(patientId, cancellationToken);
        return Ok(orders);
    }

    /// <summary>
    /// Обновить клиническое назначение
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ClinicalOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateClinicalOrderDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var order = await _orderService.UpdateAsync(id, dto, userId, cancellationToken);
            return Ok(order);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to update clinical order {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating clinical order {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Отменить клиническое назначение
    /// </summary>
    [HttpPost("{id}/cancel")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Cancel(Guid id, [FromBody] CancelClinicalOrderDto dto, CancellationToken cancellationToken)
    {
        try
        {
            dto.OrderId = id;
            var userId = GetCurrentUserId();
            if (dto.CancelledByStaffId == Guid.Empty)
                dto.CancelledByStaffId = userId;

            var result = await _orderService.CancelAsync(dto, cancellationToken);
            return Ok(new { success = result, message = "Order cancelled successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to cancel clinical order {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cancelling clinical order {Id}", id);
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

