using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RehabCenter.Application.DTOs.Rehab;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для управления планами реабилитации (Smart Rehab Core v4.0)
/// </summary>
[ApiController]
[Route("api/rehab-plans")]
[Authorize]
public class RehabPlansController : BaseController
{
    private readonly IRehabPlanningService _rehabPlanningService;
    private readonly ILogger<RehabPlansController> _logger;

    public RehabPlansController(
        IRehabPlanningService rehabPlanningService,
        ILogger<RehabPlansController> logger)
    {
        _rehabPlanningService = rehabPlanningService;
        _logger = logger;
    }

    /// <summary>
    /// Получить список планов реабилитации
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<RehabPlanDto>>> GetPlans([FromQuery] Guid? patientId, [FromQuery] Guid? courseId)
    {
        try
        {
            if (patientId.HasValue)
            {
                var plans = await _rehabPlanningService.GetPlansByPatientAsync(patientId.Value);
                return Ok(plans);
            }

            if (courseId.HasValue)
            {
                var plan = await _rehabPlanningService.GetPlanByCourseIdAsync(courseId.Value);
                if (plan == null)
                    return NotFound($"План реабилитации для курса {courseId.Value} не найден");
                return Ok(plan);
            }

            return BadRequest("Необходимо указать patientId или courseId");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении планов реабилитации");
            return StatusCode(500, "Ошибка при получении планов реабилитации");
        }
    }

    /// <summary>
    /// Получить план по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<RehabPlanDto>> GetPlan(Guid id)
    {
        try
        {
            var plan = await _rehabPlanningService.GetPlanAsync(id);
            return Ok(plan);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении плана {PlanId}", id);
            return StatusCode(500, "Ошибка при получении плана реабилитации");
        }
    }

    /// <summary>
    /// Получить план по ID курса реабилитации
    /// </summary>
    [HttpGet("by-course/{courseId}")]
    public async Task<ActionResult<RehabPlanDto>> GetPlanByCourse(Guid courseId)
    {
        try
        {
            var plan = await _rehabPlanningService.GetPlanByCourseIdAsync(courseId);
            if (plan == null)
                return NotFound($"План реабилитации для курса {courseId} не найден");
            return Ok(plan);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении плана для курса {CourseId}", courseId);
            return StatusCode(500, "Ошибка при получении плана реабилитации");
        }
    }

    /// <summary>
    /// Получить все планы пациента
    /// </summary>
    [HttpGet("by-patient/{patientId}")]
    public async Task<ActionResult<List<RehabPlanDto>>> GetPlansByPatient(Guid patientId)
    {
        try
        {
            var plans = await _rehabPlanningService.GetPlansByPatientAsync(patientId);
            return Ok(plans);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении планов для пациента {PatientId}", patientId);
            return StatusCode(500, "Ошибка при получении планов реабилитации");
        }
    }

    /// <summary>
    /// Создать план реабилитации
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<RehabPlanDto>> CreatePlan([FromBody] CreateRehabPlanDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var plan = await _rehabPlanningService.CreatePlanAsync(dto, userId);
            return CreatedAtAction(nameof(GetPlan), new { id = plan.Id }, plan);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании плана реабилитации");
            return StatusCode(500, "Ошибка при создании плана реабилитации");
        }
    }

    /// <summary>
    /// Обновить план реабилитации
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<RehabPlanDto>> UpdatePlan(Guid id, [FromBody] UpdateRehabPlanDto dto)
    {
        try
        {
            var plan = await _rehabPlanningService.UpdatePlanAsync(id, dto);
            return Ok(plan);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении плана {PlanId}", id);
            return StatusCode(500, "Ошибка при обновлении плана реабилитации");
        }
    }

    /// <summary>
    /// Добавить цель в план
    /// </summary>
    [HttpPost("{id}/goals")]
    public async Task<ActionResult<RehabGoalDto>> AddGoal(Guid id, [FromBody] CreateRehabGoalDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var goal = await _rehabPlanningService.AddGoalAsync(id, dto, userId);
            return CreatedAtAction(nameof(GetGoal), new { planId = id, goalId = goal.Id }, goal);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении цели в план {PlanId}", id);
            return StatusCode(500, "Ошибка при добавлении цели");
        }
    }

    /// <summary>
    /// Обновить цель
    /// </summary>
    [HttpPut("{planId}/goals/{goalId}")]
    public async Task<ActionResult<RehabGoalDto>> UpdateGoal(Guid planId, Guid goalId, [FromBody] UpdateRehabGoalDto dto)
    {
        try
        {
            var goal = await _rehabPlanningService.UpdateGoalAsync(goalId, dto);
            return Ok(goal);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении цели {GoalId}", goalId);
            return StatusCode(500, "Ошибка при обновлении цели");
        }
    }

    /// <summary>
    /// Получить цель по ID
    /// </summary>
    [HttpGet("{planId}/goals/{goalId}")]
    public async Task<ActionResult<RehabGoalDto>> GetGoal(Guid planId, Guid goalId)
    {
        try
        {
            var plan = await _rehabPlanningService.GetPlanAsync(planId);
            var goal = plan.Goals.FirstOrDefault(g => g.Id == goalId);
            if (goal == null)
                return NotFound($"Цель {goalId} не найдена в плане {planId}");
            return Ok(goal);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении цели {GoalId}", goalId);
            return StatusCode(500, "Ошибка при получении цели");
        }
    }

    /// <summary>
    /// Удалить цель
    /// </summary>
    [HttpDelete("{planId}/goals/{goalId}")]
    public async Task<IActionResult> DeleteGoal(Guid planId, Guid goalId)
    {
        try
        {
            await _rehabPlanningService.DeleteGoalAsync(goalId);
            return NoContent();
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении цели {GoalId}", goalId);
            return StatusCode(500, "Ошибка при удалении цели");
        }
    }

    /// <summary>
    /// Закрыть план с расчетом эффективности
    /// </summary>
    [HttpPost("{id}/close")]
    public async Task<ActionResult<RehabPlanDto>> ClosePlan(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var plan = await _rehabPlanningService.ClosePlanAsync(id, userId);
            return Ok(plan);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при закрытии плана {PlanId}", id);
            return StatusCode(500, "Ошибка при закрытии плана реабилитации");
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userIdClaim) || !Guid.TryParse(userIdClaim, out var userId))
            throw new UnauthorizedAccessException("Не удалось определить ID пользователя");
        return userId;
    }
}

