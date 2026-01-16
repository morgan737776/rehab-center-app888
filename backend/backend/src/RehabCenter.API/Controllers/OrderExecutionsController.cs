using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с листом назначений (OrderExecution)
/// Используется медсестрами для отметки выполнения назначений
/// </summary>
[ApiController]
[Route("api/clinical/[controller]")]
[Authorize]
public class OrderExecutionsController : ControllerBase
{
    private readonly IOrderExecutionService _executionService;
    private readonly ILogger<OrderExecutionsController> _logger;

    public OrderExecutionsController(
        IOrderExecutionService executionService,
        ILogger<OrderExecutionsController> logger)
    {
        _executionService = executionService;
        _logger = logger;
    }

    /// <summary>
    /// Получить выполнение назначения по ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(OrderExecutionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var execution = await _executionService.GetByIdAsync(id, cancellationToken);
        if (execution == null)
            return NotFound(new { error = $"OrderExecution with ID {id} not found" });

        return Ok(execution);
    }

    /// <summary>
    /// Получить все выполнения для назначения
    /// </summary>
    [HttpGet("order/{orderId}")]
    [ProducesResponseType(typeof(IEnumerable<OrderExecutionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByOrderId(Guid orderId, CancellationToken cancellationToken)
    {
        var executions = await _executionService.GetByOrderIdAsync(orderId, cancellationToken);
        return Ok(executions);
    }

    /// <summary>
    /// Получить лист назначений для медсестры (с фильтрами)
    /// </summary>
    [HttpGet("list")]
    [ProducesResponseType(typeof(IEnumerable<OrderExecutionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetExecutionList([FromQuery] OrderExecutionFilterDto filter, CancellationToken cancellationToken)
    {
        try
        {
            // Валидация фильтра
            if (filter == null)
            {
                filter = new OrderExecutionFilterDto();
            }

            var executions = await _executionService.GetExecutionListAsync(filter, cancellationToken);
            return Ok(executions);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid filter parameters for execution list");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting execution list. Filter: {@Filter}", filter);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Создать выполнение назначения
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderExecutionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create([FromBody] CreateOrderExecutionDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var execution = await _executionService.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = execution.Id }, execution);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to create order execution");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating order execution");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Отметить выполнение назначения как выполненное
    /// </summary>
    [HttpPost("{id}/execute")]
    [ProducesResponseType(typeof(OrderExecutionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Execute(Guid id, [FromBody] ExecuteOrderDto? dto, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var executeDto = dto ?? new ExecuteOrderDto
            {
                ExecutionId = id,
                ExecutedByStaffId = userId,
                ExecutedTime = DateTime.UtcNow
            };

            if (executeDto.ExecutionId != id)
                executeDto.ExecutionId = id;

            if (executeDto.ExecutedByStaffId == Guid.Empty)
                executeDto.ExecutedByStaffId = userId;

            var execution = await _executionService.ExecuteAsync(executeDto, cancellationToken);
            return Ok(execution);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to execute order execution {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing order execution {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Пропустить выполнение назначения
    /// </summary>
    [HttpPost("{id}/skip")]
    [ProducesResponseType(typeof(OrderExecutionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Skip(Guid id, [FromBody] string? reason, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var execution = await _executionService.SkipAsync(id, userId, reason, cancellationToken);
            return Ok(execution);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to skip order execution {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error skipping order execution {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Отказано пациентом
    /// </summary>
    [HttpPost("{id}/refuse")]
    [ProducesResponseType(typeof(OrderExecutionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refuse(Guid id, [FromBody] string? reason, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var execution = await _executionService.RefuseAsync(id, userId, reason, cancellationToken);
            return Ok(execution);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to refuse order execution {Id}", id);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error refusing order execution {Id}", id);
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Массовое выполнение назначений (для медсестер)
    /// Позволяет отметить несколько назначений как выполненные одним запросом
    /// </summary>
    [HttpPost("batch-execute")]
    [ProducesResponseType(typeof(BatchExecuteResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> BatchExecute([FromBody] BatchExecuteOrderDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            
            // Если ExecutedByStaffId не указан, используем текущего пользователя
            if (dto.ExecutedByStaffId == Guid.Empty)
                dto.ExecutedByStaffId = userId;

            var result = await _executionService.BatchExecuteAsync(dto, cancellationToken);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid batch execute request");
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to batch execute orders");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error batch executing orders");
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

