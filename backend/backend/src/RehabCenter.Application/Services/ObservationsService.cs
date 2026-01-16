using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с клиническими наблюдениями
/// V4.0: Structured Data Capture для витальных показателей, лабораторных данных, осмотров
/// </summary>
public class ObservationsService : IObservationsService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<ObservationsService> _logger;

    public ObservationsService(
        RehabCenterDbContext context,
        ILogger<ObservationsService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ClinicalObservationDto> RecordVitalsAsync(
        Guid encounterId,
        VitalsDto vitals,
        Guid performerId,
        CancellationToken cancellationToken = default)
    {
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new ArgumentException($"Encounter {encounterId} not found", nameof(encounterId));

        var observations = new List<ClinicalObservation>();
        var effectiveDateTime = DateTime.UtcNow;

        // Температура
        if (vitals.Temperature.HasValue)
        {
            observations.Add(new ClinicalObservation
            {
                EncounterId = encounterId,
                Category = "Vitals",
                Code = "BodyTemp",
                DisplayName = "Температура тела",
                Value = JsonSerializer.Serialize(new { value = vitals.Temperature.Value, unit = "C" }),
                EffectiveDateTime = effectiveDateTime,
                PerformerId = performerId,
                Status = "final",
                ReferenceRange = JsonSerializer.Serialize(new { min = 36.0, max = 37.5, unit = "C" })
            });
        }

        // Артериальное давление
        if (vitals.BloodPressureSystolic.HasValue || vitals.BloodPressureDiastolic.HasValue)
        {
            observations.Add(new ClinicalObservation
            {
                EncounterId = encounterId,
                Category = "Vitals",
                Code = "BloodPressure",
                DisplayName = "Артериальное давление",
                Value = JsonSerializer.Serialize(new
                {
                    systolic = vitals.BloodPressureSystolic,
                    diastolic = vitals.BloodPressureDiastolic,
                    unit = "mmHg"
                }),
                EffectiveDateTime = effectiveDateTime,
                PerformerId = performerId,
                Status = "final",
                ReferenceRange = JsonSerializer.Serialize(new { min = 90, max = 140, unit = "mmHg" })
            });
        }

        // ЧСС
        if (vitals.HeartRate.HasValue)
        {
            observations.Add(new ClinicalObservation
            {
                EncounterId = encounterId,
                Category = "Vitals",
                Code = "HeartRate",
                DisplayName = "Частота сердечных сокращений",
                Value = JsonSerializer.Serialize(new { value = vitals.HeartRate.Value, unit = "bpm" }),
                EffectiveDateTime = effectiveDateTime,
                PerformerId = performerId,
                Status = "final",
                ReferenceRange = JsonSerializer.Serialize(new { min = 60, max = 100, unit = "bpm" })
            });
        }

        // ЧДД
        if (vitals.RespiratoryRate.HasValue)
        {
            observations.Add(new ClinicalObservation
            {
                EncounterId = encounterId,
                Category = "Vitals",
                Code = "RespiratoryRate",
                DisplayName = "Частота дыхательных движений",
                Value = JsonSerializer.Serialize(new { value = vitals.RespiratoryRate.Value, unit = "breaths/min" }),
                EffectiveDateTime = effectiveDateTime,
                PerformerId = performerId,
                Status = "final",
                ReferenceRange = JsonSerializer.Serialize(new { min = 12, max = 20, unit = "breaths/min" })
            });
        }

        // SpO2
        if (vitals.SpO2.HasValue)
        {
            observations.Add(new ClinicalObservation
            {
                EncounterId = encounterId,
                Category = "Vitals",
                Code = "SpO2",
                DisplayName = "Сатурация кислорода",
                Value = JsonSerializer.Serialize(new { value = vitals.SpO2.Value, unit = "%" }),
                EffectiveDateTime = effectiveDateTime,
                PerformerId = performerId,
                Status = "final",
                ReferenceRange = JsonSerializer.Serialize(new { min = 95, max = 100, unit = "%" })
            });
        }

        // Вес
        if (vitals.Weight.HasValue)
        {
            observations.Add(new ClinicalObservation
            {
                EncounterId = encounterId,
                Category = "Vitals",
                Code = "BodyWeight",
                DisplayName = "Вес",
                Value = JsonSerializer.Serialize(new { value = vitals.Weight.Value, unit = "kg" }),
                EffectiveDateTime = effectiveDateTime,
                PerformerId = performerId,
                Status = "final"
            });
        }

        // Рост
        if (vitals.Height.HasValue)
        {
            observations.Add(new ClinicalObservation
            {
                EncounterId = encounterId,
                Category = "Vitals",
                Code = "BodyHeight",
                DisplayName = "Рост",
                Value = JsonSerializer.Serialize(new { value = vitals.Height.Value, unit = "cm" }),
                EffectiveDateTime = effectiveDateTime,
                PerformerId = performerId,
                Status = "final"
            });
        }

        // BMI
        if (vitals.BMI.HasValue)
        {
            observations.Add(new ClinicalObservation
            {
                EncounterId = encounterId,
                Category = "Vitals",
                Code = "BMI",
                DisplayName = "Индекс массы тела",
                Value = JsonSerializer.Serialize(new { value = vitals.BMI.Value, unit = "kg/m²" }),
                EffectiveDateTime = effectiveDateTime,
                PerformerId = performerId,
                Status = "final",
                ReferenceRange = JsonSerializer.Serialize(new { min = 18.5, max = 25.0, unit = "kg/m²" })
            });
        }

        if (observations.Any())
        {
            _context.ClinicalObservations.AddRange(observations);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Recorded {Count} vital signs for Encounter {EncounterId}",
                observations.Count, encounterId);
        }

        // Возвращаем первое наблюдение как пример
        return observations.Any()
            ? MapToDto(observations.First())
            : throw new InvalidOperationException("No vital signs to record");
    }

    public async Task<List<ClinicalObservationDto>> GetVitalsHistoryAsync(
        Guid patientId,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ClinicalObservations
            .Include(o => o.Encounter)
            .Include(o => o.Staff)
            .Where(o => !o.IsDeleted &&
                       o.Encounter.PatientId == patientId &&
                       o.Category == "Vitals");

        if (startDate.HasValue)
            query = query.Where(o => o.EffectiveDateTime >= startDate.Value);

        if (endDate.HasValue)
            query = query.Where(o => o.EffectiveDateTime <= endDate.Value);

        var observations = await query
            .OrderByDescending(o => o.EffectiveDateTime)
            .ToListAsync(cancellationToken);

        return observations.Select(MapToDto).ToList();
    }

    public async Task<ClinicalObservationDto> RecordLabResultAsync(
        Guid encounterId,
        LabResultDto labResult,
        Guid performerId,
        CancellationToken cancellationToken = default)
    {
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new ArgumentException($"Encounter {encounterId} not found", nameof(encounterId));

        var valueJson = JsonSerializer.Serialize(labResult.Value);
        var referenceRangeJson = labResult.ReferenceRange != null
            ? JsonSerializer.Serialize(labResult.ReferenceRange)
            : null;

        var observation = new ClinicalObservation
        {
            EncounterId = encounterId,
            Category = "Lab",
            Code = labResult.Code,
            DisplayName = labResult.DisplayName,
            Value = valueJson,
            EffectiveDateTime = DateTime.UtcNow,
            PerformerId = performerId,
            Status = "final",
            Interpretation = labResult.Interpretation,
            ReferenceRange = referenceRangeJson,
            Metadata = !string.IsNullOrEmpty(labResult.Notes)
                ? JsonSerializer.Serialize(new { notes = labResult.Notes })
                : null
        };

        _context.ClinicalObservations.Add(observation);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Recorded lab result {Code} for Encounter {EncounterId}",
            labResult.Code, encounterId);

        return MapToDto(observation);
    }

    public async Task<ClinicalObservationDto> RecordObservationAsync(
        Guid encounterId,
        string category,
        string code,
        object value,
        Guid performerId,
        DateTime? effectiveDateTime = null,
        CancellationToken cancellationToken = default)
    {
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new ArgumentException($"Encounter {encounterId} not found", nameof(encounterId));

        var observation = new ClinicalObservation
        {
            EncounterId = encounterId,
            Category = category,
            Code = code,
            Value = JsonSerializer.Serialize(value),
            EffectiveDateTime = effectiveDateTime ?? DateTime.UtcNow,
            PerformerId = performerId,
            Status = "final"
        };

        _context.ClinicalObservations.Add(observation);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Recorded observation {Category}/{Code} for Encounter {EncounterId}",
            category, code, encounterId);

        return MapToDto(observation);
    }

    public async Task<List<ClinicalObservationDto>> GetObservationsByEncounterAsync(
        Guid encounterId,
        string? category = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.ClinicalObservations
            .Include(o => o.Staff)
            .Where(o => !o.IsDeleted && o.EncounterId == encounterId);

        if (!string.IsNullOrEmpty(category))
            query = query.Where(o => o.Category == category);

        var observations = await query
            .OrderByDescending(o => o.EffectiveDateTime)
            .ToListAsync(cancellationToken);

        return observations.Select(MapToDto).ToList();
    }

    private ClinicalObservationDto MapToDto(ClinicalObservation observation)
    {
        var valueObj = JsonSerializer.Deserialize<object>(observation.Value) ?? new object();
        var referenceRangeObj = !string.IsNullOrEmpty(observation.ReferenceRange)
            ? JsonSerializer.Deserialize<object>(observation.ReferenceRange)
            : null;

        return new ClinicalObservationDto
        {
            Id = observation.Id,
            EncounterId = observation.EncounterId,
            Category = observation.Category,
            Code = observation.Code,
            DisplayName = observation.DisplayName,
            Value = valueObj,
            EffectiveDateTime = observation.EffectiveDateTime,
            PerformerId = observation.PerformerId,
            PerformerName = observation.Staff?.LastName + " " + observation.Staff?.FirstName,
            Status = observation.Status,
            Interpretation = observation.Interpretation,
            ReferenceRange = referenceRangeObj,
            CreatedAt = observation.CreatedAt
        };
    }
}







