using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для управления историей госпитализаций пациента
/// </summary>
[ApiController]
[Route("api/patients/{patientId}/hospitalizations")]
[Authorize]
public class PatientHospitalizationsController : BaseController
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<PatientHospitalizationsController> _logger;

    public PatientHospitalizationsController(
        RehabCenterDbContext context,
        ILogger<PatientHospitalizationsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Получить все госпитализации пациента
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<PatientHospitalizationDto>>> GetHospitalizations(Guid patientId)
    {
        try
        {
            var hospitalizations = await _context.PatientHospitalizations
                .Where(h => h.PatientId == patientId && !h.IsDeleted)
                .OrderByDescending(h => h.AdmissionDate)
                .Select(h => new PatientHospitalizationDto
                {
                    Id = h.Id,
                    PatientId = h.PatientId,
                    AdmissionDate = h.AdmissionDate,
                    DischargeDate = h.DischargeDate,
                    MedicalInstitution = h.MedicalInstitution,
                    Department = h.Department,
                    Reason = h.Reason,
                    AdmissionDiagnosis = h.AdmissionDiagnosis,
                    DischargeDiagnosis = h.DischargeDiagnosis,
                    Treatment = h.Treatment,
                    Outcome = h.Outcome,
                    Notes = h.Notes,
                    CreatedAt = h.CreatedAt
                })
                .ToListAsync();

            return Ok(hospitalizations);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении госпитализаций пациента {PatientId}", patientId);
            return StatusCode(500, "Ошибка при получении госпитализаций");
        }
    }

    /// <summary>
    /// Получить госпитализацию по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<PatientHospitalizationDto>> GetHospitalization(Guid patientId, Guid id)
    {
        try
        {
            var hospitalization = await _context.PatientHospitalizations
                .Where(h => h.Id == id && h.PatientId == patientId && !h.IsDeleted)
                .Select(h => new PatientHospitalizationDto
                {
                    Id = h.Id,
                    PatientId = h.PatientId,
                    AdmissionDate = h.AdmissionDate,
                    DischargeDate = h.DischargeDate,
                    MedicalInstitution = h.MedicalInstitution,
                    Department = h.Department,
                    Reason = h.Reason,
                    AdmissionDiagnosis = h.AdmissionDiagnosis,
                    DischargeDiagnosis = h.DischargeDiagnosis,
                    Treatment = h.Treatment,
                    Outcome = h.Outcome,
                    Notes = h.Notes,
                    CreatedAt = h.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (hospitalization == null)
                return NotFound();

            return Ok(hospitalization);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении госпитализации {Id}", id);
            return StatusCode(500, "Ошибка при получении госпитализации");
        }
    }

    /// <summary>
    /// Добавить госпитализацию
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<PatientHospitalizationDto>> CreateHospitalization(
        Guid patientId,
        [FromBody] CreatePatientHospitalizationDto dto)
    {
        try
        {
            var patientExists = await _context.Patients
                .AnyAsync(p => p.Id == patientId && !p.IsDeleted);

            if (!patientExists)
                return NotFound("Пациент не найден");

            var hospitalization = new Core.Entities.PatientHospitalization
            {
                PatientId = patientId,
                AdmissionDate = dto.AdmissionDate,
                DischargeDate = dto.DischargeDate,
                MedicalInstitution = dto.MedicalInstitution,
                Department = dto.Department,
                Reason = dto.Reason,
                AdmissionDiagnosis = dto.AdmissionDiagnosis,
                DischargeDiagnosis = dto.DischargeDiagnosis,
                Treatment = dto.Treatment,
                Outcome = dto.Outcome,
                Notes = dto.Notes
            };

            _context.PatientHospitalizations.Add(hospitalization);
            await _context.SaveChangesAsync();

            var result = new PatientHospitalizationDto
            {
                Id = hospitalization.Id,
                PatientId = hospitalization.PatientId,
                AdmissionDate = hospitalization.AdmissionDate,
                DischargeDate = hospitalization.DischargeDate,
                MedicalInstitution = hospitalization.MedicalInstitution,
                Department = hospitalization.Department,
                Reason = hospitalization.Reason,
                AdmissionDiagnosis = hospitalization.AdmissionDiagnosis,
                DischargeDiagnosis = hospitalization.DischargeDiagnosis,
                Treatment = hospitalization.Treatment,
                Outcome = hospitalization.Outcome,
                Notes = hospitalization.Notes,
                CreatedAt = hospitalization.CreatedAt
            };

            return CreatedAtAction(nameof(GetHospitalization), new { patientId, id = hospitalization.Id }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании госпитализации");
            return StatusCode(500, "Ошибка при создании госпитализации");
        }
    }

    /// <summary>
    /// Обновить госпитализацию
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<PatientHospitalizationDto>> UpdateHospitalization(
        Guid patientId,
        Guid id,
        [FromBody] UpdatePatientHospitalizationDto dto)
    {
        try
        {
            var hospitalization = await _context.PatientHospitalizations
                .FirstOrDefaultAsync(h => h.Id == id && h.PatientId == patientId && !h.IsDeleted);

            if (hospitalization == null)
                return NotFound();

            hospitalization.AdmissionDate = dto.AdmissionDate;
            hospitalization.DischargeDate = dto.DischargeDate;
            hospitalization.MedicalInstitution = dto.MedicalInstitution;
            hospitalization.Department = dto.Department;
            hospitalization.Reason = dto.Reason;
            hospitalization.AdmissionDiagnosis = dto.AdmissionDiagnosis;
            hospitalization.DischargeDiagnosis = dto.DischargeDiagnosis;
            hospitalization.Treatment = dto.Treatment;
            hospitalization.Outcome = dto.Outcome;
            hospitalization.Notes = dto.Notes;
            hospitalization.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var result = new PatientHospitalizationDto
            {
                Id = hospitalization.Id,
                PatientId = hospitalization.PatientId,
                AdmissionDate = hospitalization.AdmissionDate,
                DischargeDate = hospitalization.DischargeDate,
                MedicalInstitution = hospitalization.MedicalInstitution,
                Department = hospitalization.Department,
                Reason = hospitalization.Reason,
                AdmissionDiagnosis = hospitalization.AdmissionDiagnosis,
                DischargeDiagnosis = hospitalization.DischargeDiagnosis,
                Treatment = hospitalization.Treatment,
                Outcome = hospitalization.Outcome,
                Notes = hospitalization.Notes,
                CreatedAt = hospitalization.CreatedAt
            };

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении госпитализации {Id}", id);
            return StatusCode(500, "Ошибка при обновлении госпитализации");
        }
    }

    /// <summary>
    /// Удалить госпитализацию
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteHospitalization(Guid patientId, Guid id)
    {
        try
        {
            var hospitalization = await _context.PatientHospitalizations
                .FirstOrDefaultAsync(h => h.Id == id && h.PatientId == patientId && !h.IsDeleted);

            if (hospitalization == null)
                return NotFound();

            hospitalization.IsDeleted = true;
            hospitalization.DeletedAt = DateTime.UtcNow;
            hospitalization.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении госпитализации {Id}", id);
            return StatusCode(500, "Ошибка при удалении госпитализации");
        }
    }
}



