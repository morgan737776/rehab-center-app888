using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для управления техническими средствами реабилитации (ТСР) пациента
/// </summary>
[ApiController]
[Route("api/patients/{patientId}/tsrs")]
[Authorize]
public class PatientTSRsController : BaseController
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<PatientTSRsController> _logger;

    public PatientTSRsController(
        RehabCenterDbContext context,
        ILogger<PatientTSRsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Получить все ТСР пациента
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<PatientTSRDto>>> GetTSRs(Guid patientId)
    {
        try
        {
            var tsrs = await _context.PatientTSRs
                .Where(t => t.PatientId == patientId && !t.IsDeleted)
                .OrderByDescending(t => t.ReceivedDate)
                .Select(t => new PatientTSRDto
                {
                    Id = t.Id,
                    PatientId = t.PatientId,
                    Name = t.Name,
                    Type = t.Type,
                    ReceivedDate = t.ReceivedDate,
                    ExpiryDate = t.ExpiryDate,
                    SerialNumber = t.SerialNumber,
                    Manufacturer = t.Manufacturer,
                    Status = t.Status,
                    NeedsReplacement = t.NeedsReplacement,
                    LastServiceDate = t.LastServiceDate,
                    Notes = t.Notes,
                    CreatedAt = t.CreatedAt
                })
                .ToListAsync();

            return Ok(tsrs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении ТСР пациента {PatientId}", patientId);
            return StatusCode(500, "Ошибка при получении ТСР");
        }
    }

    /// <summary>
    /// Получить ТСР по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<PatientTSRDto>> GetTSR(Guid patientId, Guid id)
    {
        try
        {
            var tsr = await _context.PatientTSRs
                .Where(t => t.Id == id && t.PatientId == patientId && !t.IsDeleted)
                .Select(t => new PatientTSRDto
                {
                    Id = t.Id,
                    PatientId = t.PatientId,
                    Name = t.Name,
                    Type = t.Type,
                    ReceivedDate = t.ReceivedDate,
                    ExpiryDate = t.ExpiryDate,
                    SerialNumber = t.SerialNumber,
                    Manufacturer = t.Manufacturer,
                    Status = t.Status,
                    NeedsReplacement = t.NeedsReplacement,
                    LastServiceDate = t.LastServiceDate,
                    Notes = t.Notes,
                    CreatedAt = t.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (tsr == null)
                return NotFound();

            return Ok(tsr);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении ТСР {Id}", id);
            return StatusCode(500, "Ошибка при получении ТСР");
        }
    }

    /// <summary>
    /// Добавить ТСР
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<PatientTSRDto>> CreateTSR(
        Guid patientId,
        [FromBody] CreatePatientTSRDto dto)
    {
        try
        {
            var patientExists = await _context.Patients
                .AnyAsync(p => p.Id == patientId && !p.IsDeleted);

            if (!patientExists)
                return NotFound("Пациент не найден");

            var tsr = new Core.Entities.PatientTSR
            {
                PatientId = patientId,
                Name = dto.Name,
                Type = dto.Type,
                ReceivedDate = dto.ReceivedDate,
                ExpiryDate = dto.ExpiryDate,
                SerialNumber = dto.SerialNumber,
                Manufacturer = dto.Manufacturer,
                Status = dto.Status,
                NeedsReplacement = dto.NeedsReplacement,
                LastServiceDate = dto.LastServiceDate,
                Notes = dto.Notes
            };

            _context.PatientTSRs.Add(tsr);
            await _context.SaveChangesAsync();

            var result = new PatientTSRDto
            {
                Id = tsr.Id,
                PatientId = tsr.PatientId,
                Name = tsr.Name,
                Type = tsr.Type,
                ReceivedDate = tsr.ReceivedDate,
                ExpiryDate = tsr.ExpiryDate,
                SerialNumber = tsr.SerialNumber,
                Manufacturer = tsr.Manufacturer,
                Status = tsr.Status,
                NeedsReplacement = tsr.NeedsReplacement,
                LastServiceDate = tsr.LastServiceDate,
                Notes = tsr.Notes,
                CreatedAt = tsr.CreatedAt
            };

            return CreatedAtAction(nameof(GetTSR), new { patientId, id = tsr.Id }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании ТСР");
            return StatusCode(500, "Ошибка при создании ТСР");
        }
    }

    /// <summary>
    /// Обновить ТСР
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<PatientTSRDto>> UpdateTSR(
        Guid patientId,
        Guid id,
        [FromBody] UpdatePatientTSRDto dto)
    {
        try
        {
            var tsr = await _context.PatientTSRs
                .FirstOrDefaultAsync(t => t.Id == id && t.PatientId == patientId && !t.IsDeleted);

            if (tsr == null)
                return NotFound();

            tsr.Name = dto.Name;
            tsr.Type = dto.Type;
            tsr.ReceivedDate = dto.ReceivedDate;
            tsr.ExpiryDate = dto.ExpiryDate;
            tsr.SerialNumber = dto.SerialNumber;
            tsr.Manufacturer = dto.Manufacturer;
            tsr.Status = dto.Status;
            tsr.NeedsReplacement = dto.NeedsReplacement;
            tsr.LastServiceDate = dto.LastServiceDate;
            tsr.Notes = dto.Notes;
            tsr.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var result = new PatientTSRDto
            {
                Id = tsr.Id,
                PatientId = tsr.PatientId,
                Name = tsr.Name,
                Type = tsr.Type,
                ReceivedDate = tsr.ReceivedDate,
                ExpiryDate = tsr.ExpiryDate,
                SerialNumber = tsr.SerialNumber,
                Manufacturer = tsr.Manufacturer,
                Status = tsr.Status,
                NeedsReplacement = tsr.NeedsReplacement,
                LastServiceDate = tsr.LastServiceDate,
                Notes = tsr.Notes,
                CreatedAt = tsr.CreatedAt
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении ТСР {Id}", id);
            return StatusCode(500, "Ошибка при обновлении ТСР");
        }
    }

    /// <summary>
    /// Удалить ТСР
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTSR(Guid patientId, Guid id)
    {
        try
        {
            var tsr = await _context.PatientTSRs
                .FirstOrDefaultAsync(t => t.Id == id && t.PatientId == patientId && !t.IsDeleted);

            if (tsr == null)
                return NotFound();

            tsr.IsDeleted = true;
            tsr.DeletedAt = DateTime.UtcNow;
            tsr.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении ТСР {Id}", id);
            return StatusCode(500, "Ошибка при удалении ТСР");
        }
    }
}



