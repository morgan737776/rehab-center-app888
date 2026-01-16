using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с наборами назначений (Order Sets)
/// ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
/// </summary>
[ApiController]
[Route("api/clinical/order-sets")]
[Authorize]
public class OrderSetsController : ControllerBase
{
    private readonly IOrderSetService _orderSetService;
    private readonly ILogger<OrderSetsController> _logger;

    public OrderSetsController(
        IOrderSetService orderSetService,
        ILogger<OrderSetsController> logger)
    {
        _orderSetService = orderSetService;
        _logger = logger;
    }

    /// <summary>
    /// Получить доступные наборы назначений
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<OrderSetDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAvailableOrderSets(
        [FromQuery] string? suggestedICD10Code,
        [FromQuery] string? category,
        CancellationToken cancellationToken)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var orderSets = await _orderSetService.GetAvailableOrderSetsAsync(
                suggestedICD10Code: suggestedICD10Code,
                category: category,
                currentUserId: currentUserId,
                cancellationToken: cancellationToken);

            return Ok(orderSets);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting available order sets");
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Получить набор назначений по ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(OrderSetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetOrderSetById(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var orderSet = await _orderSetService.GetOrderSetByIdAsync(id, cancellationToken);
            if (orderSet == null)
                return NotFound(new { error = $"OrderSet with ID {id} not found" });

            return Ok(orderSet);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting order set {Id}", id);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Создать новый набор назначений
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderSetDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateOrderSet(
        [FromBody] CreateOrderSetDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var orderSet = await _orderSetService.CreateOrderSetAsync(dto, currentUserId, cancellationToken);
            return CreatedAtAction(nameof(GetOrderSetById), new { id = orderSet.Id }, orderSet);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order set");
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Обновить набор назначений
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(OrderSetDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateOrderSet(
        Guid id,
        [FromBody] UpdateOrderSetDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var orderSet = await _orderSetService.UpdateOrderSetAsync(id, dto, currentUserId, cancellationToken);
            return Ok(orderSet);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating order set {Id}", id);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Удалить набор назначений
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> DeleteOrderSet(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var currentUserId = GetCurrentUserId();
            var result = await _orderSetService.DeleteOrderSetAsync(id, currentUserId, cancellationToken);
            return Ok(new { success = result, message = "OrderSet deleted successfully" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting order set {Id}", id);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// ⭐ КЛЮЧЕВОЙ МЕТОД: Применить набор назначений к Encounter
    /// </summary>
    [HttpPost("{orderSetId}/apply")]
    [ProducesResponseType(typeof(ApplyOrderSetResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ApplyOrderSet(
        Guid orderSetId,
        [FromBody] ApplyOrderSetDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var currentUserId = GetCurrentUserId();

            var options = new ApplyOrderSetOptions
            {
                StartDate = dto.StartDate,
                ExcludedItemIds = dto.ExcludedItemIds,
            };

            var orders = await _orderSetService.ApplyOrderSetAsync(
                orderSetId,
                dto.EncounterId,
                currentUserId,
                options,
                cancellationToken);

            return Ok(new ApplyOrderSetResultDto
            {
                Orders = orders,
                Count = orders.Count,
                Message = $"Успешно создано {orders.Count} назначений из набора"
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error applying order set {OrderSetId} to encounter {EncounterId}", orderSetId, dto.EncounterId);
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

/// <summary>
/// DTO для результата применения набора назначений
/// </summary>
public class ApplyOrderSetResultDto
{
    public List<ClinicalOrderDto> Orders { get; set; } = new();
    public int Count { get; set; }
    public string Message { get; set; } = string.Empty;
}

