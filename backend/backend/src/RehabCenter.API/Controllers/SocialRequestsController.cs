using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RehabCenter.Application.DTOs.Rehab;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для управления социальными заявками (Smart Rehab Core v4.0)
/// </summary>
[ApiController]
[Route("api/social-requests")]
[Authorize]
public class SocialRequestsController : BaseController
{
    private readonly ISocialRequestService _socialRequestService;
    private readonly ILogger<SocialRequestsController> _logger;

    public SocialRequestsController(
        ISocialRequestService socialRequestService,
        ILogger<SocialRequestsController> logger)
    {
        _socialRequestService = socialRequestService;
        _logger = logger;
    }

    /// <summary>
    /// Получить список социальных заявок
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<SocialRequestDto>>> GetRequests([FromQuery] Guid? patientId, [FromQuery] string? status)
    {
        try
        {
            if (patientId.HasValue)
            {
                var requests = await _socialRequestService.GetRequestsByPatientAsync(patientId.Value);
                if (!string.IsNullOrEmpty(status))
                {
                    var statusEnum = Enum.Parse<Core.Enums.RequestStatus>(status, ignoreCase: true);
                    requests = requests.Where(r => r.Status == statusEnum).ToList();
                }
                return Ok(requests);
            }

            return BadRequest("Необходимо указать patientId");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении социальных заявок");
            return StatusCode(500, "Ошибка при получении социальных заявок");
        }
    }

    /// <summary>
    /// Получить заявку по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<SocialRequestDto>> GetRequest(Guid id)
    {
        try
        {
            var request = await _socialRequestService.GetRequestAsync(id);
            return Ok(request);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении заявки {RequestId}", id);
            return StatusCode(500, "Ошибка при получении социальной заявки");
        }
    }

    /// <summary>
    /// Получить все заявки пациента
    /// </summary>
    [HttpGet("by-patient/{patientId}")]
    public async Task<ActionResult<List<SocialRequestDto>>> GetRequestsByPatient(Guid patientId)
    {
        try
        {
            var requests = await _socialRequestService.GetRequestsByPatientAsync(patientId);
            return Ok(requests);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении заявок для пациента {PatientId}", patientId);
            return StatusCode(500, "Ошибка при получении социальных заявок");
        }
    }

    /// <summary>
    /// Создать социальную заявку
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<SocialRequestDto>> CreateRequest([FromBody] CreateSocialRequestDto dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var request = await _socialRequestService.CreateRequestAsync(dto, userId);
            return CreatedAtAction(nameof(GetRequest), new { id = request.Id }, request);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании социальной заявки");
            return StatusCode(500, "Ошибка при создании социальной заявки");
        }
    }

    /// <summary>
    /// Обновить социальную заявку
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<SocialRequestDto>> UpdateRequest(Guid id, [FromBody] UpdateSocialRequestDto dto)
    {
        try
        {
            var request = await _socialRequestService.UpdateRequestAsync(id, dto);
            return Ok(request);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении заявки {RequestId}", id);
            return StatusCode(500, "Ошибка при обновлении социальной заявки");
        }
    }

    /// <summary>
    /// Отправить заявку (изменить статус на Submitted)
    /// </summary>
    [HttpPost("{id}/submit")]
    public async Task<ActionResult<SocialRequestDto>> SubmitRequest(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var request = await _socialRequestService.SubmitRequestAsync(id, userId);
            return Ok(request);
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
            _logger.LogError(ex, "Ошибка при отправке заявки {RequestId}", id);
            return StatusCode(500, "Ошибка при отправке социальной заявки");
        }
    }

    /// <summary>
    /// Одобрить заявку (только для админов)
    /// </summary>
    [HttpPost("{id}/approve")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<SocialRequestDto>> ApproveRequest(Guid id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var request = await _socialRequestService.ApproveRequestAsync(id, userId);
            return Ok(request);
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
            _logger.LogError(ex, "Ошибка при одобрении заявки {RequestId}", id);
            return StatusCode(500, "Ошибка при одобрении социальной заявки");
        }
    }

    /// <summary>
    /// Отклонить заявку
    /// </summary>
    [HttpPost("{id}/reject")]
    [Authorize(Policy = "AdminOnly")]
    public async Task<ActionResult<SocialRequestDto>> RejectRequest(Guid id, [FromBody] string? reason = null)
    {
        try
        {
            var userId = GetCurrentUserId();
            var request = await _socialRequestService.RejectRequestAsync(id, userId, reason);
            return Ok(request);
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
            _logger.LogError(ex, "Ошибка при отклонении заявки {RequestId}", id);
            return StatusCode(500, "Ошибка при отклонении социальной заявки");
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



