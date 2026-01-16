using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Rehab;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities.Rehab;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с эпизодами реабилитации (RehabCycle)
/// </summary>
[ApiController]
[Route("api/rehab/cycles")]
[Authorize]
public class RehabCyclesController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<RehabCyclesController> _logger;

    public RehabCyclesController(
        RehabCenterDbContext context,
        ILogger<RehabCyclesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Получить все эпизоды реабилитации
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(List<RehabCycleDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] Guid? patientId, [FromQuery] Guid? courseId, CancellationToken cancellationToken = default)
    {
        var query = _context.RehabCycles
            .Include(c => c.Patient)
            .Include(c => c.RehabilitationCourse)
            .Include(c => c.ShrmAssessedByStaff)
            .Include(c => c.IcfProfileCreatedByStaff)
            .Include(c => c.MdtMeetings)
            .AsQueryable();

        if (patientId.HasValue)
            query = query.Where(c => c.PatientId == patientId.Value);

        if (courseId.HasValue)
            query = query.Where(c => c.RehabilitationCourseId == courseId.Value);

        var cycles = await query
            .OrderByDescending(c => c.StartDate)
            .ToListAsync(cancellationToken);

        var dtos = cycles.Select(MapToDto).ToList();
        return Ok(dtos);
    }

    /// <summary>
    /// Получить эпизод реабилитации по ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(RehabCycleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var cycle = await _context.RehabCycles
            .Include(c => c.Patient)
            .Include(c => c.RehabilitationCourse)
            .Include(c => c.ShrmAssessedByStaff)
            .Include(c => c.IcfProfileCreatedByStaff)
            .Include(c => c.MdtMeetings)
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted, cancellationToken);

        if (cycle == null)
            return NotFound(new { message = "Эпизод реабилитации не найден", id });

        return Ok(MapToDto(cycle));
    }

    /// <summary>
    /// Создать эпизод реабилитации
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(RehabCycleDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateRehabCycleDto dto, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        // Проверяем существование курса реабилитации
        var course = await _context.RehabilitationCourses
            .Include(c => c.Patient)
            .FirstOrDefaultAsync(c => c.Id == dto.RehabilitationCourseId && !c.IsDeleted, cancellationToken);

        if (course == null)
            return BadRequest(new { message = "Курс реабилитации не найден" });

        if (course.PatientId != dto.PatientId)
            return BadRequest(new { message = "Пациент не соответствует курсу реабилитации" });

        var cycle = new RehabCycle
        {
            RehabilitationCourseId = dto.RehabilitationCourseId,
            PatientId = dto.PatientId,
            EncounterId = dto.EncounterId,
            ShrmScore = dto.ShrmScore,
            IcfProfile = dto.IcfProfile,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Status = Core.Enums.RehabCycleStatus.Active,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
        };

        await _context.RehabCycles.AddAsync(cycle, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("RehabCycle {CycleId} created for Course {CourseId} by User {UserId}",
            cycle.Id, dto.RehabilitationCourseId, userId);

        return CreatedAtAction(nameof(GetById), new { id = cycle.Id }, MapToDto(cycle));
    }

    /// <summary>
    /// Обновить эпизод реабилитации
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(RehabCycleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateRehabCycleDto dto, CancellationToken cancellationToken = default)
    {
        var userId = GetCurrentUserId();

        var cycle = await _context.RehabCycles
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted, cancellationToken);

        if (cycle == null)
            return NotFound(new { message = "Эпизод реабилитации не найден", id });

        if (dto.ShrmScore.HasValue)
        {
            cycle.ShrmScore = dto.ShrmScore.Value;
            cycle.ShrmAssessmentDate = dto.ShrmAssessmentDate ?? DateTime.UtcNow;
            cycle.ShrmAssessedByStaffId = userId;
        }

        if (dto.IcfProfile != null)
        {
            cycle.IcfProfile = dto.IcfProfile;
            cycle.IcfProfileDate = dto.IcfProfileDate ?? DateTime.UtcNow;
            cycle.IcfProfileCreatedByStaffId = userId;
        }

        if (dto.EndDate.HasValue)
            cycle.EndDate = dto.EndDate.Value;

        if (dto.Status.HasValue)
            cycle.Status = dto.Status.Value;

        if (dto.Notes != null)
            cycle.Notes = dto.Notes;

        cycle.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("RehabCycle {CycleId} updated by User {UserId}", id, userId);

        return Ok(MapToDto(cycle));
    }

    /// <summary>
    /// Удалить эпизод реабилитации (мягкое удаление)
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        var cycle = await _context.RehabCycles
            .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted, cancellationToken);

        if (cycle == null)
            return NotFound(new { message = "Эпизод реабилитации не найден", id });

        cycle.IsDeleted = true;
        cycle.DeletedAt = DateTime.UtcNow;
        cycle.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("RehabCycle {CycleId} deleted", id);

        return NoContent();
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (Guid.TryParse(userIdClaim, out var userId))
            return userId;

        throw new UnauthorizedAccessException("User ID not found in token");
    }

    private RehabCycleDto MapToDto(RehabCycle cycle)
    {
        var mdtMeetings = cycle.MdtMeetings
            .Where(m => !m.IsDeleted)
            .Select(m => new MdtMeetingDto
            {
                Id = m.Id,
                RehabCycleId = m.RehabCycleId,
                EncounterId = m.EncounterId,
                ProtocolNumber = m.ProtocolNumber,
                MeetingDate = m.MeetingDate,
                Status = m.Status,
                CreatedAt = m.CreatedAt,
                UpdatedAt = m.UpdatedAt,
            })
            .ToList();

        return new RehabCycleDto
        {
            Id = cycle.Id,
            RehabilitationCourseId = cycle.RehabilitationCourseId,
            PatientId = cycle.PatientId,
            PatientName = cycle.Patient?.FullName,
            EncounterId = cycle.EncounterId,
            ShrmScore = cycle.ShrmScore,
            ShrmAssessmentDate = cycle.ShrmAssessmentDate,
            ShrmAssessedByStaffId = cycle.ShrmAssessedByStaffId,
            ShrmAssessedByStaffName = cycle.ShrmAssessedByStaff?.FullName,
            IcfProfile = cycle.IcfProfile,
            IcfProfileDate = cycle.IcfProfileDate,
            IcfProfileCreatedByStaffId = cycle.IcfProfileCreatedByStaffId,
            IcfProfileCreatedByStaffName = cycle.IcfProfileCreatedByStaff?.FullName,
            StartDate = cycle.StartDate,
            EndDate = cycle.EndDate,
            Status = cycle.Status,
            Notes = cycle.Notes,
            RehabPlanId = cycle.RehabPlanId,
            MdtMeetings = mdtMeetings,
            CreatedAt = cycle.CreatedAt,
            UpdatedAt = cycle.UpdatedAt,
        };
    }
}

