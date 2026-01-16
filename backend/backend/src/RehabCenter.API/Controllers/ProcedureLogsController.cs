using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ProcedureLogsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;

    public ProcedureLogsController(RehabCenterDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] DateTime? startDate,
        [FromQuery] DateTime? endDate,
        [FromQuery] Guid? patientId,
        [FromQuery] Guid? staffId)
    {
        var query = _context.ProcedureLogs
            .Where(p => !p.IsDeleted)
            .Include(p => p.Appointment)
                .ThenInclude(a => a.Patient)
            .Include(p => p.Appointment)
                .ThenInclude(a => a.Service)
            .Include(p => p.CompletedByStaff)
            .AsQueryable();

        if (startDate.HasValue)
            query = query.Where(p => p.CompletedDateTime >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(p => p.CompletedDateTime <= endDate.Value);

        if (patientId.HasValue)
            query = query.Where(p => p.Appointment.PatientId == patientId.Value);

        if (staffId.HasValue)
            query = query.Where(p => p.CompletedByStaffId == staffId.Value);

        var logs = await query
            .OrderByDescending(p => p.CompletedDateTime)
            .ToListAsync();

        var result = logs.Select(p => new
        {
            p.Id,
            AppointmentId = p.AppointmentId,
            PatientId = p.Appointment.PatientId,
            PatientName = $"{p.Appointment.Patient.LastName} {p.Appointment.Patient.FirstName}",
            ServiceName = p.Appointment.Service.Name,
            p.CompletedDateTime,
            p.ActualDurationMinutes,
            ScheduledDurationMinutes = p.Appointment.DurationMinutes,
            p.Observations,
            p.PatientResponse,
            p.Recommendations,
            p.NextActions,
            CompletedByStaffId = p.CompletedByStaffId,
            CompletedByStaffName = $"{p.CompletedByStaff.LastName} {p.CompletedByStaff.FirstName}",
            SessionMetricsJson = p.SessionMetricsJson
        });

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var log = await _context.ProcedureLogs
            .Where(p => p.Id == id && !p.IsDeleted)
            .Include(p => p.Appointment)
                .ThenInclude(a => a.Patient)
            .Include(p => p.Appointment)
                .ThenInclude(a => a.Service)
            .Include(p => p.CompletedByStaff)
            .FirstOrDefaultAsync();

        if (log == null)
            return NotFound();

        var result = new
        {
            log.Id,
            AppointmentId = log.AppointmentId,
            PatientId = log.Appointment.PatientId,
            PatientName = $"{log.Appointment.Patient.LastName} {log.Appointment.Patient.FirstName}",
            ServiceName = log.Appointment.Service.Name,
            log.CompletedDateTime,
            log.ActualDurationMinutes,
            ScheduledDurationMinutes = log.Appointment.DurationMinutes,
            log.Observations,
            log.PatientResponse,
            log.Recommendations,
            log.NextActions,
            CompletedByStaffId = log.CompletedByStaffId,
            CompletedByStaffName = $"{log.CompletedByStaff.LastName} {log.CompletedByStaff.FirstName}",
            SessionMetricsJson = log.SessionMetricsJson
        };

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> Create([FromBody] CreateProcedureLogDto dto)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .FirstOrDefaultAsync(a => a.Id == dto.AppointmentId && !a.IsDeleted);

        if (appointment == null)
            return NotFound(new { message = "Назначение не найдено", appointmentId = dto.AppointmentId });

        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null || !Guid.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var staff = await _context.Staff.FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted);
        if (staff == null)
            return BadRequest(new { message = "Персонал не найден для текущего пользователя" });

        var log = new ProcedureLog
        {
            AppointmentId = dto.AppointmentId,
            CompletedDateTime = dto.CompletedDateTime ?? DateTime.UtcNow,
            ActualDurationMinutes = dto.ActualDurationMinutes,
            Observations = dto.Observations,
            PatientResponse = dto.PatientResponse,
            SessionMetricsJson = dto.SessionMetricsJson,
            Recommendations = dto.Recommendations,
            NextActions = dto.NextActions,
            CompletedByStaffId = staff.Id
        };

        // Обновляем статус назначения
        appointment.Status = Core.Enums.AppointmentStatus.Completed;
        appointment.ActualStartTime = dto.ActualStartTime;
        appointment.ActualEndTime = dto.CompletedDateTime ?? DateTime.UtcNow;

        _context.ProcedureLogs.Add(log);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = log.Id }, log);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProcedureLogDto dto)
    {
        var log = await _context.ProcedureLogs
            .FirstOrDefaultAsync(l => l.Id == id && !l.IsDeleted);
        
        if (log == null)
            return NotFound(new { message = "Журнал процедуры не найден", logId = id });

        log.Observations = dto.Observations ?? log.Observations;
        log.PatientResponse = dto.PatientResponse ?? log.PatientResponse;
        log.SessionMetricsJson = dto.SessionMetricsJson ?? log.SessionMetricsJson;
        log.Recommendations = dto.Recommendations ?? log.Recommendations;
        log.NextActions = dto.NextActions ?? log.NextActions;
        log.ActualDurationMinutes = dto.ActualDurationMinutes ?? log.ActualDurationMinutes;
        log.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(log);
    }
}

public class CreateProcedureLogDto
{
    public Guid AppointmentId { get; set; }
    public DateTime? CompletedDateTime { get; set; }
    public int ActualDurationMinutes { get; set; }
    public DateTime? ActualStartTime { get; set; }
    public string? Observations { get; set; }
    public string? PatientResponse { get; set; }
    public string? SessionMetricsJson { get; set; }
    public string? Recommendations { get; set; }
    public string? NextActions { get; set; }
}

public class UpdateProcedureLogDto
{
    public int? ActualDurationMinutes { get; set; }
    public string? Observations { get; set; }
    public string? PatientResponse { get; set; }
    public string? SessionMetricsJson { get; set; }
    public string? Recommendations { get; set; }
    public string? NextActions { get; set; }
}


