using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Application.DTOs.Clinical;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MedicationsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly IDrugInteractionService _drugInteractionService;

    public MedicationsController(
        RehabCenterDbContext context,
        IDrugInteractionService drugInteractionService)
    {
        _context = context;
        _drugInteractionService = drugInteractionService;
    }

    [HttpGet("patient/{patientId}")]
    public async Task<IActionResult> GetByPatient(Guid patientId, [FromQuery] bool? activeOnly = null)
    {
        var query = _context.Medications
            .Where(m => m.PatientId == patientId && !m.IsDeleted)
            .Include(m => m.PrescribedByStaff)
            .AsQueryable();

        if (activeOnly == true)
        {
            query = query.Where(m => m.IsActive && 
                (m.EndDate == null || m.EndDate >= DateTime.UtcNow));
        }

        var medications = await query
            .OrderByDescending(m => m.StartDate)
            .Select(m => new
            {
                m.Id,
                m.Name,
                m.Dosage,
                m.Frequency,
                m.Route,
                m.StartDate,
                m.EndDate,
                m.IsActive,
                PrescribedBy = m.PrescribedByStaff != null 
                    ? $"{m.PrescribedByStaff.LastName} {m.PrescribedByStaff.FirstName}" 
                    : m.PrescribedBy,
                m.Indication,
                m.Notes,
                m.Interactions,
                m.BeforeMeal,
                m.AfterMeal,
                m.WithFood
            })
            .ToListAsync();

        return Ok(medications);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var medication = await _context.Medications
            .Include(m => m.Patient)
            .Include(m => m.PrescribedByStaff)
            .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);

        if (medication == null)
            return NotFound();

        var result = new
        {
            medication.Id,
            medication.PatientId,
            PatientName = $"{medication.Patient.LastName} {medication.Patient.FirstName}",
            medication.Name,
            medication.Dosage,
            medication.Frequency,
            medication.Route,
            medication.StartDate,
            medication.EndDate,
            medication.IsActive,
            PrescribedBy = medication.PrescribedByStaff != null 
                ? $"{medication.PrescribedByStaff.LastName} {medication.PrescribedByStaff.FirstName}" 
                : medication.PrescribedBy,
            medication.PrescribedByStaffId,
            medication.Indication,
            medication.Notes,
            medication.Interactions,
            medication.BeforeMeal,
            medication.AfterMeal,
            medication.WithFood
        };

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> Create([FromBody] CreateMedicationDto dto)
    {
        var patient = await _context.Patients.FindAsync(dto.PatientId);
        if (patient == null || patient.IsDeleted)
            return NotFound(new { message = "Пациент не найден" });

        // Проверка взаимодействий с другими лекарствами
        var activeMedications = await _context.Medications
            .Where(m => m.PatientId == dto.PatientId && 
                       !m.IsDeleted && 
                       m.IsActive && 
                       (m.EndDate == null || m.EndDate >= DateTime.UtcNow))
            .ToListAsync();

        // Проверяем взаимодействия с существующими лекарствами
        var existingMedications = await _context.Medications
            .Where(m => m.PatientId == dto.PatientId && 
                       !m.IsDeleted && 
                       m.IsActive && 
                       (m.EndDate == null || m.EndDate >= DateTime.UtcNow))
            .Select(m => m.Id)
            .ToListAsync();

        var interactions = new List<string>();
        var interactionWarnings = new List<object>();

        // Проверяем взаимодействия если указан DrugId
        DrugInteractionCheckResultDto? interactionCheck = null;
        if (dto.DrugId.HasValue)
        {
            interactionCheck = await _drugInteractionService.CheckInteractionsAsync(
                dto.DrugId.Value,
                dto.PatientId);

            if (interactionCheck.HasInteractions)
            {
                foreach (var interaction in interactionCheck.Interactions)
                {
                    var message = $"{interaction.Drug1Name} + {interaction.Drug2Name}: {interaction.Description}";
                    interactions.Add(message);

                    interactionWarnings.Add(new
                    {
                        severity = interaction.SeverityLevel,
                        drug1 = interaction.Drug1Name,
                        drug2 = interaction.Drug2Name,
                        description = interaction.Description,
                        clinicalSignificance = interaction.ClinicalSignificance,
                        recommendations = interaction.Recommendations,
                        requiresMonitoring = interaction.RequiresMonitoring,
                        canBeTakenTogether = interaction.CanPrescribeTogether
                    });
                }
            }
        }

        var medication = new Medication
        {
            PatientId = dto.PatientId,
            Name = dto.Name,
            Dosage = dto.Dosage,
            Frequency = dto.Frequency,
            Route = dto.Route,
            StartDate = dto.StartDate ?? DateTime.UtcNow,
            EndDate = dto.EndDate,
            IsActive = true,
            PrescribedBy = dto.PrescribedBy,
            PrescribedByStaffId = dto.PrescribedByStaffId,
            ClinicalOrderId = dto.ClinicalOrderId,
            AppointmentId = dto.AppointmentId,
            DrugId = dto.DrugId,
            Indication = dto.Indication,
            Notes = dto.Notes,
            Interactions = interactions.Any() ? string.Join("; ", interactions) : null,
            BeforeMeal = dto.BeforeMeal ?? false,
            AfterMeal = dto.AfterMeal ?? false,
            WithFood = dto.WithFood ?? false
        };

        _context.Medications.Add(medication);
        await _context.SaveChangesAsync();

        // Если есть критические взаимодействия, возвращаем предупреждение
        if (interactionCheck != null && interactionCheck.HasCriticalInteractions)
        {
            return StatusCode(422, new
            {
                medication = new
                {
                    medication.Id,
                    medication.Name,
                    medication.Dosage,
                    medication.Frequency
                },
                warnings = interactionWarnings,
                criticalWarning = "Обнаружены критические взаимодействия! Назначение не рекомендуется.",
                interactions = interactionCheck.Interactions,
                canPrescribe = false
            });
        }

        // Возвращаем предупреждения о взаимодействиях
        var response = new
        {
            medication = new
            {
                medication.Id,
                medication.Name,
                medication.Dosage,
                medication.Frequency,
                medication.Route,
                medication.StartDate,
                medication.EndDate,
                medication.IsActive,
                medication.Indication,
                medication.Notes
            },
            interactions = interactionWarnings,
            hasWarnings = interactionWarnings.Any()
        };

        return CreatedAtAction(
            nameof(GetByPatient),
            new { patientId = medication.PatientId },
            response);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMedicationDto dto)
    {
        var medication = await _context.Medications.FindAsync(id);
        if (medication == null || medication.IsDeleted)
            return NotFound();

        if (!string.IsNullOrEmpty(dto.Name)) medication.Name = dto.Name;
        if (dto.Dosage != null) medication.Dosage = dto.Dosage;
        if (dto.Frequency != null) medication.Frequency = dto.Frequency;
        if (dto.Route != null) medication.Route = dto.Route;
        if (dto.StartDate.HasValue) medication.StartDate = dto.StartDate.Value;
        if (dto.EndDate.HasValue) medication.EndDate = dto.EndDate;
        if (dto.IsActive.HasValue) medication.IsActive = dto.IsActive.Value;
        if (dto.Indication != null) medication.Indication = dto.Indication;
        if (dto.Notes != null) medication.Notes = dto.Notes;
        if (dto.BeforeMeal.HasValue) medication.BeforeMeal = dto.BeforeMeal.Value;
        if (dto.AfterMeal.HasValue) medication.AfterMeal = dto.AfterMeal.Value;
        if (dto.WithFood.HasValue) medication.WithFood = dto.WithFood.Value;

        medication.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(medication);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var medication = await _context.Medications.FindAsync(id);
        if (medication == null || medication.IsDeleted)
            return NotFound();

        medication.IsDeleted = true;
        medication.DeletedAt = DateTime.UtcNow;
        medication.IsActive = false;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Лекарство удалено" });
    }

    [HttpPost("{id}/deactivate")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> Deactivate(Guid id, [FromBody] DeactivateMedicationDto dto)
    {
        var medication = await _context.Medications.FindAsync(id);
        if (medication == null || medication.IsDeleted)
            return NotFound();

        medication.IsActive = false;
        medication.EndDate = dto.EndDate ?? DateTime.UtcNow;
        medication.Notes = dto.Notes != null 
            ? $"{medication.Notes}\nОтменено: {dto.Notes}" 
            : medication.Notes;
        medication.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(medication);
    }

    [HttpGet("patient/{patientId}/interactions")]
    public async Task<IActionResult> CheckInteractions(Guid patientId)
    {
        var medications = await _context.Medications
            .Where(m => m.PatientId == patientId && 
                       !m.IsDeleted && 
                       m.IsActive && 
                       (m.EndDate == null || m.EndDate >= DateTime.UtcNow))
            .ToListAsync();

        if (medications.Count < 2)
        {
            return Ok(new 
            { 
                medications = medications.Select(m => new { m.Id, m.Name, m.Dosage, m.Frequency }), 
                interactions = new List<object>(),
                message = "Недостаточно лекарств для проверки взаимодействий"
            });
        }

        // Проверяем взаимодействия через сервис
        var drugIds = medications
            .Where(m => m.DrugId.HasValue)
            .Select(m => m.DrugId!.Value)
            .ToList();

        DrugInteractionCheckResultDto? interactionCheck = null;
        if (drugIds.Count >= 2)
        {
            interactionCheck = await _drugInteractionService.CheckMultipleDrugsInteractionsAsync(
                drugIds);
        }

        var interactions = interactionCheck?.Interactions ?? new List<DrugInteractionDto>();

        return Ok(new 
        { 
            medications = medications.Select(m => new { m.Id, m.Name, m.Dosage, m.Frequency, m.Route }), 
            interactions = interactions.Select(i => new
            {
                drug1 = i.Drug1Name,
                drug2 = i.Drug2Name,
                severity = i.SeverityLevel,
                description = i.Description,
                clinicalSignificance = i.ClinicalSignificance,
                recommendations = i.Recommendations,
                requiresMonitoring = i.RequiresMonitoring,
                canBeTakenTogether = i.CanPrescribeTogether
            }),
            hasInteractions = interactionCheck?.HasInteractions ?? false,
            hasCriticalInteractions = interactionCheck?.HasCriticalInteractions ?? false,
            criticalCount = interactions.Count(i => i.SeverityLevel == "Critical" || i.SeverityLevel == "Критическое"),
            majorCount = interactions.Count(i => i.SeverityLevel == "Major" || i.SeverityLevel == "Серьезное"),
            moderateCount = interactions.Count(i => i.SeverityLevel == "Moderate" || i.SeverityLevel == "Умеренное"),
            minorCount = interactions.Count(i => i.SeverityLevel == "Minor" || i.SeverityLevel == "Незначительное"),
            recommendations = interactionCheck?.Recommendations
        });
    }
}

public class CreateMedicationDto
{
    public Guid PatientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Route { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? PrescribedBy { get; set; }
    public Guid? PrescribedByStaffId { get; set; }
    public Guid? ClinicalOrderId { get; set; }
    public Guid? AppointmentId { get; set; }
    public Guid? DrugId { get; set; }
    public string? Indication { get; set; }
    public string? Notes { get; set; }
    public bool? BeforeMeal { get; set; }
    public bool? AfterMeal { get; set; }
    public bool? WithFood { get; set; }
}

public class UpdateMedicationDto
{
    public string? Name { get; set; }
    public string? Dosage { get; set; }
    public string? Frequency { get; set; }
    public string? Route { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool? IsActive { get; set; }
    public string? Indication { get; set; }
    public string? Notes { get; set; }
    public bool? BeforeMeal { get; set; }
    public bool? AfterMeal { get; set; }
    public bool? WithFood { get; set; }
}

public class DeactivateMedicationDto
{
    public DateTime? EndDate { get; set; }
    public string? Notes { get; set; }
}

public class CheckInteractionsDto
{
    public Guid DrugId { get; set; }
    public Guid PatientId { get; set; }
}

public class MedicationRecommendationRequestDto
{
    public Guid DrugId { get; set; }
    public Guid PatientId { get; set; }
}



