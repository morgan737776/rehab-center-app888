using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Rehab;
using RehabCenter.Infrastructure.Data;
using AutoMapper;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для интеллектуальных подсказок МКФ кодов (Smart Rehab Core v4.0)
/// </summary>
[ApiController]
[Route("api/clinical/suggestions")]
[Authorize]
public class ClinicalSuggestionsController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<ClinicalSuggestionsController> _logger;

    public ClinicalSuggestionsController(
        RehabCenterDbContext context,
        IMapper mapper,
        ILogger<ClinicalSuggestionsController> logger)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
    }

    /// <summary>
    /// Получить подсказки МКФ кодов для диагноза (ICD-10)
    /// </summary>
    [HttpGet("icf-by-diagnosis/{icd10CodeId}")]
    [ProducesResponseType(typeof(List<IcfSuggestionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSuggestedIcfCodesByDiagnosis(
        Guid icd10CodeId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Проверяем существование ICD10 кода
            var icd10Code = await _context.ICD10Codes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == icd10CodeId && !c.IsDeleted, cancellationToken);

            if (icd10Code == null)
            {
                return NotFound(new { error = $"ICD-10 код с ID {icd10CodeId} не найден" });
            }

            // Получаем связи диагноза с МКФ кодами
            var links = await _context.DiagnosisIcfLinks
                .Include(l => l.ICFCode)
                .Include(l => l.ICD10Code)
                .AsNoTracking()
                .Where(l => l.ICD10CodeId == icd10CodeId && !l.IsDeleted)
                .OrderByDescending(l => l.Strength) // Сначала высокая сила связи
                .ThenByDescending(l => l.UsageCount) // Потом по частоте использования
                .ToListAsync(cancellationToken);

            var suggestions = links.Select(link => new IcfSuggestionDto
            {
                ICFCodeId = link.ICFCodeId,
                Code = link.ICFCode.Code,
                Description = link.ICFCode.Description,
                Category = link.ICFCode.Category,
                Strength = link.Strength,
                ClinicalContext = link.ClinicalContext,
                UsageCount = link.UsageCount
            }).ToList();

            _logger.LogInformation(
                "Found {Count} ICF suggestions for ICD-10 code {ICD10CodeId} ({Code})",
                suggestions.Count, icd10CodeId, icd10Code.Code);

            return Ok(suggestions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting ICF suggestions for diagnosis {ICD10CodeId}", icd10CodeId);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Получить подсказки МКФ кодов для случая обслуживания (на основе всех диагнозов)
    /// </summary>
    [HttpGet("icf-by-encounter/{encounterId}")]
    [ProducesResponseType(typeof(List<IcfSuggestionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSuggestedIcfCodesByEncounter(
        Guid encounterId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Проверяем существование Encounter
            var encounter = await _context.Encounters
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);

            if (encounter == null)
            {
                return NotFound(new { error = $"Encounter с ID {encounterId} не найден" });
            }

            // Получаем все диагнозы для Encounter
            var diagnoses = await _context.EncounterDiagnoses
                .AsNoTracking()
                .Where(d => d.EncounterId == encounterId && !d.IsDeleted)
                .ToListAsync(cancellationToken);

            if (!diagnoses.Any())
            {
                return Ok(new List<IcfSuggestionDto>());
            }

            // Получаем ICD10CodeId для всех диагнозов
            var icd10Codes = diagnoses
                .Select(d => d.ICD10Code)
                .Where(code => !string.IsNullOrEmpty(code))
                .Distinct()
                .ToList();

            // Получаем ID кодов МКБ-10 из базы
            var icd10CodeIds = await _context.ICD10Codes
                .AsNoTracking()
                .Where(c => icd10Codes.Contains(c.Code) && !c.IsDeleted)
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);

            if (!icd10CodeIds.Any())
            {
                return Ok(new List<IcfSuggestionDto>());
            }

            // Получаем все связи диагнозов с МКФ кодами
            var links = await _context.DiagnosisIcfLinks
                .Include(l => l.ICFCode)
                .Include(l => l.ICD10Code)
                .AsNoTracking()
                .Where(l => icd10CodeIds.Contains(l.ICD10CodeId) && !l.IsDeleted)
                .OrderByDescending(l => l.Strength)
                .ThenByDescending(l => l.UsageCount)
                .ToListAsync(cancellationToken);

            // Группируем по ICFCodeId, чтобы исключить дубликаты и выбрать лучшую связь
            var suggestions = links
                .GroupBy(l => l.ICFCodeId)
                .Select(g => g.OrderByDescending(l => l.Strength).ThenByDescending(l => l.UsageCount).First())
                .Select(link => new IcfSuggestionDto
                {
                    ICFCodeId = link.ICFCodeId,
                    Code = link.ICFCode.Code,
                    Description = link.ICFCode.Description,
                    Category = link.ICFCode.Category,
                    Strength = link.Strength,
                    ClinicalContext = link.ClinicalContext,
                    UsageCount = link.UsageCount
                })
                .ToList();

            _logger.LogInformation(
                "Found {Count} ICF suggestions for Encounter {EncounterId} based on {DiagnosisCount} diagnoses",
                suggestions.Count, encounterId, diagnoses.Count);

            return Ok(suggestions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting ICF suggestions for encounter {EncounterId}", encounterId);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }

    /// <summary>
    /// Получить подсказки МКФ кодов для пациента (на основе всех диагнозов пациента)
    /// </summary>
    [HttpGet("icf-by-patient/{patientId}")]
    [ProducesResponseType(typeof(List<IcfSuggestionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSuggestedIcfCodesByPatient(
        Guid patientId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Проверяем существование пациента
            var patient = await _context.Patients
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == patientId && !p.IsDeleted, cancellationToken);

            if (patient == null)
            {
                return NotFound(new { error = $"Пациент с ID {patientId} не найден" });
            }

            // Получаем все диагнозы пациента (из EncounterDiagnoses и Diagnosis)
            var encounterDiagnoses = await _context.Encounters
                .Where(e => e.PatientId == patientId && !e.IsDeleted)
                .Join(
                    _context.EncounterDiagnoses.Where(d => !d.IsDeleted),
                    e => e.Id,
                    d => d.EncounterId,
                    (e, d) => d.ICD10Code)
                .Distinct()
                .ToListAsync(cancellationToken);

            var patientDiagnoses = await _context.Diagnoses
                .Where(d => d.PatientId == patientId && !d.IsDeleted)
                .Select(d => d.ICD10Code)
                .Where(code => !string.IsNullOrEmpty(code))
                .Distinct()
                .ToListAsync(cancellationToken);

            var allIcd10Codes = encounterDiagnoses
                .Concat(patientDiagnoses)
                .Where(code => !string.IsNullOrEmpty(code))
                .Distinct()
                .ToList();

            if (!allIcd10Codes.Any())
            {
                return Ok(new List<IcfSuggestionDto>());
            }

            // Получаем ID кодов МКБ-10 из базы
            var icd10CodeIds = await _context.ICD10Codes
                .AsNoTracking()
                .Where(c => allIcd10Codes.Contains(c.Code) && !c.IsDeleted)
                .Select(c => c.Id)
                .ToListAsync(cancellationToken);

            if (!icd10CodeIds.Any())
            {
                return Ok(new List<IcfSuggestionDto>());
            }

            // Получаем все связи диагнозов с МКФ кодами
            var links = await _context.DiagnosisIcfLinks
                .Include(l => l.ICFCode)
                .Include(l => l.ICD10Code)
                .AsNoTracking()
                .Where(l => icd10CodeIds.Contains(l.ICD10CodeId) && !l.IsDeleted)
                .OrderByDescending(l => l.Strength)
                .ThenByDescending(l => l.UsageCount)
                .ToListAsync(cancellationToken);

            // Группируем по ICFCodeId, чтобы исключить дубликаты и выбрать лучшую связь
            var suggestions = links
                .GroupBy(l => l.ICFCodeId)
                .Select(g => g.OrderByDescending(l => l.Strength).ThenByDescending(l => l.UsageCount).First())
                .Select(link => new IcfSuggestionDto
                {
                    ICFCodeId = link.ICFCodeId,
                    Code = link.ICFCode.Code,
                    Description = link.ICFCode.Description,
                    Category = link.ICFCode.Category,
                    Strength = link.Strength,
                    ClinicalContext = link.ClinicalContext,
                    UsageCount = link.UsageCount
                })
                .ToList();

            _logger.LogInformation(
                "Found {Count} ICF suggestions for Patient {PatientId} based on {DiagnosisCount} diagnoses",
                suggestions.Count, patientId, allIcd10Codes.Count);

            return Ok(suggestions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting ICF suggestions for patient {PatientId}", patientId);
            return StatusCode(500, new { error = "Internal server error", message = ex.Message });
        }
    }
}

