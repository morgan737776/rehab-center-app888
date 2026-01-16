using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Rehab;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с встречами МДБ (Мультидисциплинарная Бригада)
/// </summary>
[ApiController]
[Route("api/rehab/mdt-meetings")]
[Authorize]
public class MdtMeetingsController : ControllerBase
{
    private readonly IMdtService _mdtService;
    private readonly ILogger<MdtMeetingsController> _logger;

    public MdtMeetingsController(
        IMdtService mdtService,
        ILogger<MdtMeetingsController> logger)
    {
        _mdtService = mdtService;
        _logger = logger;
    }

    /// <summary>
    /// Создать встречу МДБ
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(MdtMeetingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateMdtMeetingDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = GetCurrentUserId();
            var meeting = await _mdtService.CreateMeetingAsync(dto, userId, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = meeting.Id }, meeting);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Failed to create MdtMeeting: {Message}", ex.Message);
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating MdtMeeting");
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Получить встречу МДБ по ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(MdtMeetingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var meeting = await _mdtService.GetMeetingAsync(id, cancellationToken);
            return Ok(meeting);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    /// <summary>
    /// Получить все встречи МДБ для эпизода реабилитации
    /// </summary>
    [HttpGet("cycle/{cycleId}")]
    [ProducesResponseType(typeof(List<MdtMeetingDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByCycle(Guid cycleId, CancellationToken cancellationToken = default)
    {
        var meetings = await _mdtService.GetMeetingsByCycleAsync(cycleId, cancellationToken);
        return Ok(meetings);
    }

    /// <summary>
    /// Обновить встречу МДБ
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(MdtMeetingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMdtMeetingDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var userId = GetCurrentUserId();
            var meeting = await _mdtService.UpdateMeetingAsync(id, dto, userId, cancellationToken);
            return Ok(meeting);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating MdtMeeting {MeetingId}", id);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Подписать протокол МДБ
    /// </summary>
    [HttpPost("{id}/sign")]
    [ProducesResponseType(typeof(MdtMeetingDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SignProtocol(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var signedByStaffId = GetCurrentUserId();
            var meeting = await _mdtService.SignProtocolAsync(id, signedByStaffId, cancellationToken);
            return Ok(meeting);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error signing MdtMeeting protocol {MeetingId}", id);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Сгенерировать протокол МДБ (PDF/HTML)
    /// </summary>
    [HttpGet("{id}/protocol")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GenerateProtocol(Guid id, [FromQuery] string format = "pdf", CancellationToken cancellationToken = default)
    {
        try
        {
            var protocolBytes = await _mdtService.GenerateProtocolAsync(id, format, cancellationToken);

            if (format.ToLower() == "pdf")
            {
                return File(protocolBytes, "application/pdf", $"Протокол_МДБ_{id}.pdf");
            }
            else
            {
                return File(protocolBytes, "text/html", $"Протокол_МДБ_{id}.html");
            }
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (NotImplementedException ex)
        {
            return StatusCode(501, new { error = "Format not implemented", message = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating MdtMeeting protocol {MeetingId}", id);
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

