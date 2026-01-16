using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для управления событиями пациента (падения, обострения и т.д.)
/// </summary>
[ApiController]
[Route("api/patients/{patientId}/events")]
[Authorize]
public class PatientEventsController : BaseController
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<PatientEventsController> _logger;

    public PatientEventsController(
        RehabCenterDbContext context,
        ILogger<PatientEventsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Получить все события пациента
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<PatientEventDto>>> GetEvents(
        Guid patientId,
        [FromQuery] Core.Enums.EventType? eventType = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            var query = _context.PatientEvents
                .Where(e => e.PatientId == patientId && !e.IsDeleted);

            if (eventType.HasValue)
                query = query.Where(e => e.EventType == eventType.Value);

            if (fromDate.HasValue)
                query = query.Where(e => e.EventDate >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(e => e.EventDate <= toDate.Value);

            var events = await query
                .OrderByDescending(e => e.EventDate)
                .Select(e => new PatientEventDto
                {
                    Id = e.Id,
                    PatientId = e.PatientId,
                    EventType = e.EventType,
                    EventDate = e.EventDate,
                    Description = e.Description,
                    Location = e.Location,
                    Consequences = e.Consequences,
                    ActionsTaken = e.ActionsTaken,
                    ReportedByStaffId = e.ReportedByStaffId,
                    Notes = e.Notes,
                    CreatedAt = e.CreatedAt
                })
                .ToListAsync();

            return Ok(events);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении событий пациента {PatientId}", patientId);
            return StatusCode(500, "Ошибка при получении событий");
        }
    }

    /// <summary>
    /// Получить событие по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<PatientEventDto>> GetEvent(Guid patientId, Guid id)
    {
        try
        {
            var eventEntity = await _context.PatientEvents
                .Where(e => e.Id == id && e.PatientId == patientId && !e.IsDeleted)
                .Select(e => new PatientEventDto
                {
                    Id = e.Id,
                    PatientId = e.PatientId,
                    EventType = e.EventType,
                    EventDate = e.EventDate,
                    Description = e.Description,
                    Location = e.Location,
                    Consequences = e.Consequences,
                    ActionsTaken = e.ActionsTaken,
                    ReportedByStaffId = e.ReportedByStaffId,
                    Notes = e.Notes,
                    CreatedAt = e.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (eventEntity == null)
                return NotFound();

            return Ok(eventEntity);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении события {Id}", id);
            return StatusCode(500, "Ошибка при получении события");
        }
    }

    /// <summary>
    /// Добавить событие
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<PatientEventDto>> CreateEvent(
        Guid patientId,
        [FromBody] CreatePatientEventDto dto)
    {
        try
        {
            var patientExists = await _context.Patients
                .AnyAsync(p => p.Id == patientId && !p.IsDeleted);

            if (!patientExists)
                return NotFound("Пациент не найден");

            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var currentUserId))
            {
                return Unauthorized();
            }

            var eventEntity = new Core.Entities.PatientEvent
            {
                PatientId = patientId,
                EventType = dto.EventType,
                EventDate = dto.EventDate,
                Description = dto.Description,
                Location = dto.Location,
                Consequences = dto.Consequences,
                ActionsTaken = dto.ActionsTaken,
                ReportedByStaffId = currentUserId,
                Notes = dto.Notes
            };

            _context.PatientEvents.Add(eventEntity);
            await _context.SaveChangesAsync();

            var result = new PatientEventDto
            {
                Id = eventEntity.Id,
                PatientId = eventEntity.PatientId,
                EventType = eventEntity.EventType,
                EventDate = eventEntity.EventDate,
                Description = eventEntity.Description,
                Location = eventEntity.Location,
                Consequences = eventEntity.Consequences,
                ActionsTaken = eventEntity.ActionsTaken,
                ReportedByStaffId = eventEntity.ReportedByStaffId,
                Notes = eventEntity.Notes,
                CreatedAt = eventEntity.CreatedAt
            };

            return CreatedAtAction(nameof(GetEvent), new { patientId, id = eventEntity.Id }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании события");
            return StatusCode(500, "Ошибка при создании события");
        }
    }

    /// <summary>
    /// Обновить событие
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<PatientEventDto>> UpdateEvent(
        Guid patientId,
        Guid id,
        [FromBody] UpdatePatientEventDto dto)
    {
        try
        {
            var eventEntity = await _context.PatientEvents
                .FirstOrDefaultAsync(e => e.Id == id && e.PatientId == patientId && !e.IsDeleted);

            if (eventEntity == null)
                return NotFound();

            eventEntity.EventType = dto.EventType;
            eventEntity.EventDate = dto.EventDate;
            eventEntity.Description = dto.Description;
            eventEntity.Location = dto.Location;
            eventEntity.Consequences = dto.Consequences;
            eventEntity.ActionsTaken = dto.ActionsTaken;
            eventEntity.Notes = dto.Notes;
            eventEntity.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var result = new PatientEventDto
            {
                Id = eventEntity.Id,
                PatientId = eventEntity.PatientId,
                EventType = eventEntity.EventType,
                EventDate = eventEntity.EventDate,
                Description = eventEntity.Description,
                Location = eventEntity.Location,
                Consequences = eventEntity.Consequences,
                ActionsTaken = eventEntity.ActionsTaken,
                ReportedByStaffId = eventEntity.ReportedByStaffId,
                Notes = eventEntity.Notes,
                CreatedAt = eventEntity.CreatedAt
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении события {Id}", id);
            return StatusCode(500, "Ошибка при обновлении события");
        }
    }

    /// <summary>
    /// Удалить событие
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteEvent(Guid patientId, Guid id)
    {
        try
        {
            var eventEntity = await _context.PatientEvents
                .FirstOrDefaultAsync(e => e.Id == id && e.PatientId == patientId && !e.IsDeleted);

            if (eventEntity == null)
                return NotFound();

            eventEntity.IsDeleted = true;
            eventEntity.DeletedAt = DateTime.UtcNow;
            eventEntity.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении события {Id}", id);
            return StatusCode(500, "Ошибка при удалении события");
        }
    }
}

