using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для управления историей операций пациента
/// </summary>
[ApiController]
[Route("api/patients/{patientId}/surgeries")]
[Authorize]
public class PatientSurgeriesController : BaseController
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<PatientSurgeriesController> _logger;

    public PatientSurgeriesController(
        RehabCenterDbContext context,
        ILogger<PatientSurgeriesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Получить все операции пациента
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<PatientSurgeryDto>>> GetSurgeries(Guid patientId)
    {
        try
        {
            var surgeries = await _context.PatientSurgeries
                .Where(s => s.PatientId == patientId && !s.IsDeleted)
                .OrderByDescending(s => s.SurgeryDate)
                .Select(s => new PatientSurgeryDto
                {
                    Id = s.Id,
                    PatientId = s.PatientId,
                    SurgeryDate = s.SurgeryDate,
                    SurgeryType = s.SurgeryType,
                    MedicalInstitution = s.MedicalInstitution,
                    Surgeon = s.Surgeon,
                    Indication = s.Indication,
                    Outcome = s.Outcome,
                    Complications = s.Complications,
                    Notes = s.Notes,
                    CreatedAt = s.CreatedAt
                })
                .ToListAsync();

            return Ok(surgeries);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении операций пациента {PatientId}", patientId);
            return StatusCode(500, "Ошибка при получении операций");
        }
    }

    /// <summary>
    /// Получить операцию по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<PatientSurgeryDto>> GetSurgery(Guid patientId, Guid id)
    {
        try
        {
            var surgery = await _context.PatientSurgeries
                .Where(s => s.Id == id && s.PatientId == patientId && !s.IsDeleted)
                .Select(s => new PatientSurgeryDto
                {
                    Id = s.Id,
                    PatientId = s.PatientId,
                    SurgeryDate = s.SurgeryDate,
                    SurgeryType = s.SurgeryType,
                    MedicalInstitution = s.MedicalInstitution,
                    Surgeon = s.Surgeon,
                    Indication = s.Indication,
                    Outcome = s.Outcome,
                    Complications = s.Complications,
                    Notes = s.Notes,
                    CreatedAt = s.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (surgery == null)
                return NotFound();

            return Ok(surgery);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении операции {Id}", id);
            return StatusCode(500, "Ошибка при получении операции");
        }
    }

    /// <summary>
    /// Добавить операцию
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<PatientSurgeryDto>> CreateSurgery(
        Guid patientId,
        [FromBody] CreatePatientSurgeryDto dto)
    {
        try
        {
            var patientExists = await _context.Patients
                .AnyAsync(p => p.Id == patientId && !p.IsDeleted);

            if (!patientExists)
                return NotFound("Пациент не найден");

            var surgery = new Core.Entities.PatientSurgery
            {
                PatientId = patientId,
                SurgeryDate = dto.SurgeryDate,
                SurgeryType = dto.SurgeryType,
                MedicalInstitution = dto.MedicalInstitution,
                Surgeon = dto.Surgeon,
                Indication = dto.Indication,
                Outcome = dto.Outcome,
                Complications = dto.Complications,
                Notes = dto.Notes
            };

            _context.PatientSurgeries.Add(surgery);
            await _context.SaveChangesAsync();

            var result = new PatientSurgeryDto
            {
                Id = surgery.Id,
                PatientId = surgery.PatientId,
                SurgeryDate = surgery.SurgeryDate,
                SurgeryType = surgery.SurgeryType,
                MedicalInstitution = surgery.MedicalInstitution,
                Surgeon = surgery.Surgeon,
                Indication = surgery.Indication,
                Outcome = surgery.Outcome,
                Complications = surgery.Complications,
                Notes = surgery.Notes,
                CreatedAt = surgery.CreatedAt
            };

            return CreatedAtAction(nameof(GetSurgery), new { patientId, id = surgery.Id }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании операции");
            return StatusCode(500, "Ошибка при создании операции");
        }
    }

    /// <summary>
    /// Обновить операцию
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<PatientSurgeryDto>> UpdateSurgery(
        Guid patientId,
        Guid id,
        [FromBody] UpdatePatientSurgeryDto dto)
    {
        try
        {
            var surgery = await _context.PatientSurgeries
                .FirstOrDefaultAsync(s => s.Id == id && s.PatientId == patientId && !s.IsDeleted);

            if (surgery == null)
                return NotFound();

            surgery.SurgeryDate = dto.SurgeryDate;
            surgery.SurgeryType = dto.SurgeryType;
            surgery.MedicalInstitution = dto.MedicalInstitution;
            surgery.Surgeon = dto.Surgeon;
            surgery.Indication = dto.Indication;
            surgery.Outcome = dto.Outcome;
            surgery.Complications = dto.Complications;
            surgery.Notes = dto.Notes;
            surgery.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var result = new PatientSurgeryDto
            {
                Id = surgery.Id,
                PatientId = surgery.PatientId,
                SurgeryDate = surgery.SurgeryDate,
                SurgeryType = surgery.SurgeryType,
                MedicalInstitution = surgery.MedicalInstitution,
                Surgeon = surgery.Surgeon,
                Indication = surgery.Indication,
                Outcome = surgery.Outcome,
                Complications = surgery.Complications,
                Notes = surgery.Notes,
                CreatedAt = surgery.CreatedAt
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении операции {Id}", id);
            return StatusCode(500, "Ошибка при обновлении операции");
        }
    }

    /// <summary>
    /// Удалить операцию
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteSurgery(Guid patientId, Guid id)
    {
        try
        {
            var surgery = await _context.PatientSurgeries
                .FirstOrDefaultAsync(s => s.Id == id && s.PatientId == patientId && !s.IsDeleted);

            if (surgery == null)
                return NotFound();

            surgery.IsDeleted = true;
            surgery.DeletedAt = DateTime.UtcNow;
            surgery.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении операции {Id}", id);
            return StatusCode(500, "Ошибка при удалении операции");
        }
    }
}



