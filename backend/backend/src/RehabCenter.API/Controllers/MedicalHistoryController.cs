using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MedicalHistoryController : ControllerBase
{
    private readonly RehabCenterDbContext _context;

    public MedicalHistoryController(RehabCenterDbContext context)
    {
        _context = context;
    }

    [HttpGet("patient/{patientId}")]
    public async Task<IActionResult> GetByPatient(
        Guid patientId,
        [FromQuery] string? entryType = null,
        [FromQuery] string? category = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = _context.MedicalHistoryEntries
            .AsNoTracking() // Добавляем AsNoTracking для read-only запросов
            .Where(e => e.PatientId == patientId && !e.IsDeleted)
            .Include(e => e.CreatedByStaff)
            .Include(e => e.RelatedAppointment)
            .Include(e => e.RelatedCourse)
            .Include(e => e.RelatedDocument)
            .AsSplitQuery() // Оптимизация: разделение запросов для уменьшения N+1 проблем
            .AsQueryable();

        if (!string.IsNullOrEmpty(entryType))
        {
            query = query.Where(e => e.EntryType == entryType);
        }

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(e => e.Category == category);
        }

        if (startDate.HasValue)
        {
            query = query.Where(e => e.EntryDate >= startDate.Value);
        }

        if (endDate.HasValue)
        {
            query = query.Where(e => e.EntryDate <= endDate.Value);
        }

        var total = await query.CountAsync();

        var entriesList = await query
            .OrderByDescending(e => e.EntryDate)
            .ThenByDescending(e => e.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Загружаем диагнозы отдельно для всех записей
        var diagnosisIds = entriesList
            .Where(e => e.RelatedDiagnosisId.HasValue)
            .Select(e => e.RelatedDiagnosisId.Value)
            .Distinct()
            .ToList();
        
        var diagnoses = await _context.Diagnoses
            .AsNoTracking()
            .Where(d => diagnosisIds.Contains(d.Id) && !d.IsDeleted)
            .Select(d => new
            {
                d.Id,
                ICD10Code = !string.IsNullOrWhiteSpace(d.ICD10Code) ? d.ICD10Code : (d.ICD10Reference != null ? d.ICD10Reference.Code : ""),
                ICD10Description = !string.IsNullOrWhiteSpace(d.ICD10Description) ? d.ICD10Description : (d.ICD10Reference != null ? d.ICD10Reference.Description : "")
            })
            .ToListAsync();
        
        var diagnosesDict = diagnoses.ToDictionary(d => d.Id);

        var entries = entriesList.Select(e => new
        {
            e.Id,
            e.EntryType,
            e.Title,
            e.Description,
            e.EntryDate,
            e.Category,
            Tags = !string.IsNullOrEmpty(e.Tags) 
                ? System.Text.Json.JsonSerializer.Deserialize<string[]>(e.Tags) 
                : Array.Empty<string>(),
            CreatedBy = e.CreatedByStaff != null
                ? $"{e.CreatedByStaff.LastName} {e.CreatedByStaff.FirstName}"
                : null,
            e.CreatedByStaffId,
            RelatedDiagnosis = e.RelatedDiagnosisId.HasValue && diagnosesDict.TryGetValue(e.RelatedDiagnosisId.Value, out var diag) 
                ? diag 
                : null,
            RelatedAppointment = e.RelatedAppointment != null ? new
            {
                e.RelatedAppointment.Id,
                e.RelatedAppointment.ScheduledDateTime
            } : null,
            RelatedCourse = e.RelatedCourse != null ? new
            {
                e.RelatedCourse.Id,
                e.RelatedCourse.StartDate
            } : null,
            RelatedDocument = e.RelatedDocument != null ? new
            {
                e.RelatedDocument.Id,
                e.RelatedDocument.FileName,
                e.RelatedDocument.Category
            } : null,
            e.VitalSignsJson,
            e.CreatedAt
        }).ToList();

        return Ok(new { items = entries, total, page, pageSize });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var entry = await _context.MedicalHistoryEntries
            .Include(e => e.Patient)
            .Include(e => e.CreatedByStaff)
            .Include(e => e.RelatedDiagnosis)
            .Include(e => e.RelatedAppointment)
            .Include(e => e.RelatedCourse)
            .Include(e => e.RelatedDocument)
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted);

        if (entry == null)
            return NotFound();

        var result = new
        {
            entry.Id,
            entry.PatientId,
            PatientName = $"{entry.Patient.LastName} {entry.Patient.FirstName}",
            entry.EntryType,
            entry.Title,
            entry.Description,
            entry.EntryDate,
            entry.Category,
            Tags = !string.IsNullOrEmpty(entry.Tags) ? System.Text.Json.JsonSerializer.Deserialize<string[]>(entry.Tags) : Array.Empty<string>(),
            CreatedBy = entry.CreatedByStaff != null
                ? $"{entry.CreatedByStaff.LastName} {entry.CreatedByStaff.FirstName}"
                : null,
            entry.CreatedByStaffId,
            RelatedDiagnosis = entry.RelatedDiagnosis != null ? new
            {
                entry.RelatedDiagnosis.Id,
                entry.RelatedDiagnosis.ICD10Code,
                entry.RelatedDiagnosis.ICD10Description
            } : null,
            RelatedAppointment = entry.RelatedAppointment != null ? new
            {
                entry.RelatedAppointment.Id,
                entry.RelatedAppointment.ScheduledDateTime
            } : null,
            RelatedCourse = entry.RelatedCourse != null ? new
            {
                entry.RelatedCourse.Id,
                entry.RelatedCourse.StartDate
            } : null,
            RelatedDocument = entry.RelatedDocument != null ? new
            {
                entry.RelatedDocument.Id,
                entry.RelatedDocument.FileName,
                entry.RelatedDocument.Category
            } : null,
            entry.VitalSignsJson,
            entry.CreatedAt,
            entry.UpdatedAt
        };

        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> Create([FromBody] CreateMedicalHistoryEntryDto dto)
    {
        var patient = await _context.Patients.FindAsync(dto.PatientId);
        if (patient == null || patient.IsDeleted)
            return NotFound(new { message = "Пациент не найден" });

        var entry = new MedicalHistoryEntry
        {
            PatientId = dto.PatientId,
            EntryType = dto.EntryType,
            Title = dto.Title,
            Description = dto.Description,
            EntryDate = dto.EntryDate ?? DateTime.UtcNow,
            Category = dto.Category,
            Tags = dto.Tags != null ? System.Text.Json.JsonSerializer.Serialize(dto.Tags) : null,
            CreatedByStaffId = dto.CreatedByStaffId,
            RelatedDiagnosisId = dto.RelatedDiagnosisId,
            RelatedAppointmentId = dto.RelatedAppointmentId,
            RelatedCourseId = dto.RelatedCourseId,
            RelatedDocumentId = dto.RelatedDocumentId,
            VitalSignsJson = dto.VitalSignsJson != null 
                ? System.Text.Json.JsonSerializer.Serialize(dto.VitalSignsJson) 
                : null
        };

        _context.MedicalHistoryEntries.Add(entry);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = entry.Id }, entry);
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMedicalHistoryEntryDto dto)
    {
        var entry = await _context.MedicalHistoryEntries.FindAsync(id);
        if (entry == null || entry.IsDeleted)
            return NotFound();

        if (!string.IsNullOrEmpty(dto.EntryType)) entry.EntryType = dto.EntryType;
        if (!string.IsNullOrEmpty(dto.Title)) entry.Title = dto.Title;
        if (dto.Description != null) entry.Description = dto.Description;
        if (dto.EntryDate.HasValue) entry.EntryDate = dto.EntryDate.Value;
        if (dto.Category != null) entry.Category = dto.Category;
        if (dto.Tags != null) entry.Tags = System.Text.Json.JsonSerializer.Serialize(dto.Tags);
        if (dto.RelatedDiagnosisId.HasValue) entry.RelatedDiagnosisId = dto.RelatedDiagnosisId;
        if (dto.RelatedAppointmentId.HasValue) entry.RelatedAppointmentId = dto.RelatedAppointmentId;
        if (dto.RelatedCourseId.HasValue) entry.RelatedCourseId = dto.RelatedCourseId;
        if (dto.RelatedDocumentId.HasValue) entry.RelatedDocumentId = dto.RelatedDocumentId;
        if (dto.VitalSignsJson != null) entry.VitalSignsJson = System.Text.Json.JsonSerializer.Serialize(dto.VitalSignsJson);

        entry.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(entry);
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var entry = await _context.MedicalHistoryEntries.FindAsync(id);
        if (entry == null || entry.IsDeleted)
            return NotFound();

        entry.IsDeleted = true;
        entry.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Запись удалена" });
    }

    [HttpGet("patient/{patientId}/timeline")]
    public async Task<IActionResult> GetTimeline(
        Guid patientId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var query = _context.MedicalHistoryEntries
            .Where(e => e.PatientId == patientId && !e.IsDeleted)
            .Include(e => e.CreatedByStaff)
            .AsQueryable();

        if (startDate.HasValue)
            query = query.Where(e => e.EntryDate >= startDate.Value);
        if (endDate.HasValue)
            query = query.Where(e => e.EntryDate <= endDate.Value);

        var entries = await query
            .OrderByDescending(e => e.EntryDate)
            .ThenByDescending(e => e.CreatedAt)
            .Select(e => new
            {
                e.Id,
                e.EntryType,
                e.Title,
                e.Description,
                e.EntryDate,
                e.Category,
                CreatedBy = e.CreatedByStaff != null
                    ? $"{e.CreatedByStaff.LastName} {e.CreatedByStaff.FirstName}"
                    : null,
                e.CreatedAt
            })
            .ToListAsync();

        // Группировка по датам для timeline
        var timeline = entries
            .GroupBy(e => e.EntryDate.Date)
            .OrderByDescending(g => g.Key)
            .Select(g => new
            {
                date = g.Key,
                entries = g.Select(e => new
                {
                    e.Id,
                    e.EntryType,
                    e.Title,
                    e.Description,
                    e.Category,
                    e.CreatedBy,
                    e.CreatedAt
                })
            });

        return Ok(timeline);
    }

    [HttpGet("patient/{patientId}/summary")]
    public async Task<IActionResult> GetSummary(Guid patientId)
    {
        var summary = new
        {
            totalEntries = await _context.MedicalHistoryEntries
                .CountAsync(e => e.PatientId == patientId && !e.IsDeleted),
            byType = await _context.MedicalHistoryEntries
                .Where(e => e.PatientId == patientId && !e.IsDeleted)
                .GroupBy(e => e.EntryType)
                .Select(g => new { type = g.Key, count = g.Count() })
                .ToListAsync(),
            byCategory = await _context.MedicalHistoryEntries
                .Where(e => e.PatientId == patientId && !e.IsDeleted && e.Category != null)
                .GroupBy(e => e.Category)
                .Select(g => new { category = g.Key, count = g.Count() })
                .ToListAsync(),
            lastEntry = await _context.MedicalHistoryEntries
                .Where(e => e.PatientId == patientId && !e.IsDeleted)
                .OrderByDescending(e => e.EntryDate)
                .Select(e => new { e.EntryDate, e.EntryType, e.Title })
                .FirstOrDefaultAsync()
        };

        return Ok(summary);
    }
}

public class CreateMedicalHistoryEntryDto
{
    public Guid PatientId { get; set; }
    public string EntryType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? EntryDate { get; set; }
    public string? Category { get; set; }
    public string[]? Tags { get; set; }
    public Guid? CreatedByStaffId { get; set; }
    public Guid? RelatedDiagnosisId { get; set; }
    public Guid? RelatedAppointmentId { get; set; }
    public Guid? RelatedCourseId { get; set; }
    public Guid? RelatedDocumentId { get; set; }
    public object? VitalSignsJson { get; set; }
}

public class UpdateMedicalHistoryEntryDto
{
    public string? EntryType { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public DateTime? EntryDate { get; set; }
    public string? Category { get; set; }
    public string[]? Tags { get; set; }
    public Guid? RelatedDiagnosisId { get; set; }
    public Guid? RelatedAppointmentId { get; set; }
    public Guid? RelatedCourseId { get; set; }
    public Guid? RelatedDocumentId { get; set; }
    public object? VitalSignsJson { get; set; }
}

