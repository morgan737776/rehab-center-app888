using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using RehabCenter.Application.DTOs.Patients;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Application.Specifications;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Security.Claims;
using DotNetCore.CAP;
using MediatR;
using RehabCenter.Application.Events;
using RehabCenter.Core.Entities.Clinical;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PatientsController : ControllerBase
{
    private readonly IPatientService _patientService;
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<PatientsController> _logger;
    private readonly ICacheService _cache;
    private readonly IConfiguration _configuration;
    private readonly ICapPublisher _capPublisher;
    private readonly IMediator _mediator;
    private readonly IAuditService _auditService;

    public PatientsController(
        IPatientService patientService, 
        RehabCenterDbContext context, 
        ILogger<PatientsController> logger,
        ICacheService cache,
        IConfiguration configuration,
        ICapPublisher capPublisher,
        IMediator mediator,
        IAuditService auditService)
    {
        _patientService = patientService;
        _context = context;
        _logger = logger;
        _cache = cache;
        _configuration = configuration;
        _capPublisher = capPublisher;
        _mediator = mediator;
        _auditService = auditService;
    }

    /// <summary>
    /// Получить список всех пациентов с фильтрацией
    /// </summary>
    /// <param name="search">Поиск по имени, фамилии, телефону, email</param>
    /// <param name="page">Номер страницы</param>
    /// <param name="pageSize">Размер страницы</param>
    /// <param name="gender">Фильтр по полу (0 - Мужской, 1 - Женский)</param>
    /// <param name="minAge">Минимальный возраст</param>
    /// <param name="maxAge">Максимальный возраст</param>
    /// <param name="hasActiveCourses">Только с активными курсами реабилитации</param>
    /// <param name="hasDiagnoses">Только с диагнозами</param>
    /// <param name="createdFrom">Фильтр по дате создания (от)</param>
    /// <param name="createdTo">Фильтр по дате создания (до)</param>
    /// <returns>Список пациентов</returns>
    /// <response code="200">Список пациентов успешно получен</response>
    /// <response code="401">Пользователь не авторизован</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<PatientDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] int? gender,
        [FromQuery] int? minAge,
        [FromQuery] int? maxAge,
        [FromQuery] bool? hasActiveCourses,
        [FromQuery] bool? hasDiagnoses,
        [FromQuery] DateTime? createdFrom,
        [FromQuery] DateTime? createdTo)
    {
        try
        {
        // Кэшируем только запросы без фильтров (полный список)
        var hasFilters = !string.IsNullOrWhiteSpace(search) || 
                        gender.HasValue || 
                        minAge.HasValue || 
                        maxAge.HasValue || 
                        hasActiveCourses.HasValue || 
                        hasDiagnoses.HasValue || 
                        createdFrom.HasValue || 
                        createdTo.HasValue;
        
        var cacheKey = !hasFilters 
            ? "patients:list:all"
            : null;
        
        if (cacheKey != null)
        {
            var cached = await _cache.GetAsync<List<PatientDto>>(cacheKey);
            if (cached != null)
            {
                return Ok(cached);
            }
        }

        // Используем Specification Pattern для базовой фильтрации ДО проекции
        var activeSpec = new ActivePatientSpecification();
        var specExpression = activeSpec.ToExpression();
        
        // Прямая проекция в DTO без AutoMapper, чтобы исключить возможные ошибки маппинга
        var patientsQuery = _context.Patients
            .Where(specExpression); // Применяем спецификацию на уровне Patient entity
        
        // Применяем дополнительные фильтры с использованием спецификаций ДО проекции
        if (minAge.HasValue || maxAge.HasValue)
        {
            var ageSpec = new PatientByAgeSpecification(minAge, maxAge);
            var ageExpression = ageSpec.ToExpression();
            patientsQuery = patientsQuery.Where(ageExpression);
        }
        if (hasActiveCourses.HasValue && hasActiveCourses.Value)
        {
            var coursesSpec = new PatientWithActiveCoursesSpecification();
            var coursesExpression = coursesSpec.ToExpression();
            patientsQuery = patientsQuery.Where(coursesExpression);
        }
        if (hasDiagnoses.HasValue && hasDiagnoses.Value)
        {
            var diagnosesSpec = new PatientWithDiagnosesSpecification();
            var diagnosesExpression = diagnosesSpec.ToExpression();
            patientsQuery = patientsQuery.Where(diagnosesExpression);
        }
        
        // Оптимизация: используем подзапросы вместо Count() в Select для избежания N+1
        // EF Core оптимизирует такие запросы в один SQL запрос с JOIN
        var baseQuery = patientsQuery
            .Select(p => new
            {
                p.Id,
                p.FirstName,
                p.LastName,
                p.MiddleName,
                p.DateOfBirth,
                p.Gender,
                p.Phone,
                p.Email,
                p.Address,
                p.RegisteredAddress,
                p.ActualAddress,
                p.PassportSeries,
                p.PassportNumber,
                p.PassportIssuedBy,
                p.PassportIssueDate,
                p.PassportSubdivisionCode,
                p.SNILS,
                p.MedicalPolicy,
                p.DisabilityGroup,
                p.LegalCapacityStatus,
                p.GuardianFullName,
                p.GuardianRelation,
                p.GuardianPhone,
                p.GuardianPassportSeries,
                p.GuardianPassportNumber,
                p.GuardianDecisionBasis,
                p.GuardianDocumentNumber,
                p.GuardianDocumentDate,
                p.CreatedAt,
                p.ExternalEMKId,
                p.IsEMKSynced,
                p.LastSyncedWithEMK,
                // Используем подзапросы - EF Core оптимизирует их в один запрос
                DiagnosesCount = _context.Diagnoses.Count(d => !d.IsDeleted && d.PatientId == p.Id),
                ActiveCoursesCount = _context.RehabilitationCourses.Count(c => !c.IsDeleted && 
                    c.Status == Core.Enums.CourseStatus.Active && c.PatientId == p.Id),
            })
            .AsNoTracking();

        // Дополнительные фильтры на уровне DTO (после проекции)
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.ToLower();
            baseQuery = baseQuery.Where(p =>
                (p.LastName + " " + p.FirstName + " " + (p.MiddleName ?? "")).ToLower().Contains(s) ||
                (p.Phone ?? "").ToLower().Contains(s) ||
                (p.Email ?? "").ToLower().Contains(s) ||
                (p.SNILS ?? "").ToLower().Contains(s) ||
                (p.MedicalPolicy ?? "").ToLower().Contains(s));
        }
        if (gender.HasValue)
        {
            baseQuery = baseQuery.Where(p => (int)p.Gender == gender.Value);
        }
        if (createdFrom.HasValue)
        {
            baseQuery = baseQuery.Where(p => p.CreatedAt >= createdFrom.Value);
        }
        if (createdTo.HasValue)
        {
            baseQuery = baseQuery.Where(p => p.CreatedAt <= createdTo.Value);
        }

        var rows = await baseQuery.ToListAsync();

        // Возраст считаем на стороне приложения
        int CalcAge(DateTime dob)
        {
            var today = DateTime.Today;
            var age = today.Year - dob.Year;
            if (today.DayOfYear < dob.DayOfYear) age--;
            return age;
        }

        var result = rows.Select(p => new PatientDto
        {
            Id = p.Id,
            FirstName = p.FirstName,
            LastName = p.LastName,
            MiddleName = p.MiddleName,
            FullName = $"{p.LastName} {p.FirstName} {p.MiddleName}".Trim(),
            DateOfBirth = p.DateOfBirth,
            Age = CalcAge(p.DateOfBirth),
            Gender = p.Gender,
            Phone = p.Phone,
            Email = p.Email,
            Address = p.Address,
            RegisteredAddress = p.RegisteredAddress,
            ActualAddress = p.ActualAddress,
            PassportSeries = p.PassportSeries,
            PassportNumber = p.PassportNumber,
            PassportIssuedBy = p.PassportIssuedBy,
            PassportIssueDate = p.PassportIssueDate,
            PassportSubdivisionCode = p.PassportSubdivisionCode,
            SNILS = p.SNILS,
            MedicalPolicy = p.MedicalPolicy,
            DisabilityGroup = p.DisabilityGroup,
            LegalCapacityStatus = p.LegalCapacityStatus,
            GuardianFullName = p.GuardianFullName,
            GuardianRelation = p.GuardianRelation,
            GuardianPhone = p.GuardianPhone,
            GuardianPassportSeries = p.GuardianPassportSeries,
            GuardianPassportNumber = p.GuardianPassportNumber,
            GuardianDecisionBasis = p.GuardianDecisionBasis,
            GuardianDocumentNumber = p.GuardianDocumentNumber,
            GuardianDocumentDate = p.GuardianDocumentDate,
            CreatedAt = p.CreatedAt,
            DiagnosesCount = p.DiagnosesCount,
            ActiveCoursesCount = p.ActiveCoursesCount,
            ExternalEMKId = p.ExternalEMKId,
            IsEMKSynced = p.IsEMKSynced,
            LastSyncedWithEMK = p.LastSyncedWithEMK,
        });

        // Дополнительные фильтры по вычисляемым полям после материализации
        if (minAge.HasValue) result = result.Where(x => x.Age >= minAge.Value);
        if (maxAge.HasValue) result = result.Where(x => x.Age <= maxAge.Value);
        if (hasDiagnoses.HasValue) result = result.Where(x => hasDiagnoses.Value ? x.DiagnosesCount > 0 : x.DiagnosesCount == 0);
        if (hasActiveCourses.HasValue) result = result.Where(x => hasActiveCourses.Value ? x.ActiveCoursesCount > 0 : x.ActiveCoursesCount == 0);

        var resultList = result.ToList();
        
        // Кэшируем только полные списки (без фильтров)
        if (cacheKey != null)
        {
            var ttlMinutes = _configuration.GetValue<int>("Cache:DefaultTTLMinutes", 10);
            await _cache.SetWithTagsAsync(
                cacheKey, 
                resultList, 
                new[] { "patients", "patients:list" }, 
                TimeSpan.FromMinutes(ttlMinutes));
        }

        return Ok(resultList);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка пациентов");
            return StatusCode(500, new { message = "Ошибка при получении списка пациентов", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить пациента по ID
    /// </summary>
    /// <param name="id">ID пациента</param>
    /// <returns>Данные пациента</returns>
    /// <response code="200">Пациент успешно найден</response>
    /// <response code="404">Пациент не найден</response>
    /// <response code="401">Пользователь не авторизован</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(PatientDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetById(Guid id)
    {
        // Кэшируем отдельные пациенты
        var cacheKey = $"patients:item:{id}";
        var cached = await _cache.GetAsync<PatientDto>(cacheKey);
        if (cached != null)
        {
            // Логируем доступ к персональным данным (FZ-152 compliance)
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            await _auditService.LogPersonalDataAccessAsync(
                userId,
                id,
                "View_Card",
                "Medical Care",
                ipAddress);
            
            return Ok(cached);
        }

        try
        {
            var patient = await _patientService.GetByIdAsync(id);
            
            // Логируем доступ к персональным данным (FZ-152 compliance)
            if (patient != null)
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
                await _auditService.LogPersonalDataAccessAsync(
                    userId,
                    id,
                    "View_Card",
                    "Medical Care",
                    ipAddress);
            }
            
            // Сохраняем в кэш
            if (patient != null)
            {
                var ttlMinutes = _configuration.GetValue<int>("Cache:DefaultTTLMinutes", 10);
                await _cache.SetWithTagsAsync(
                    cacheKey, 
                    patient, 
                    new[] { "patients", $"patients:{id}" }, 
                    TimeSpan.FromMinutes(ttlMinutes));
            }
            
            return Ok(patient);
        }
        catch (KeyNotFoundException)
        {
            // Проверяем, существует ли пациент вообще (включая удаленных)
            var anyPatient = await _context.Patients
                .AsNoTracking()
                .IgnoreQueryFilters()
                .AnyAsync(p => p.Id == id);
            
            if (!anyPatient)
            {
                return NotFound(new { message = "Пациент не найден", patientId = id });
            }
            else
            {
                return NotFound(new { message = "Пациент был удален", patientId = id });
            }
        }
    }

    /// <summary>
    /// Получить клинический контекст пациента (для "шапки" медицинского интерфейса)
    /// Содержит критически важную информацию: аллергии, хронические заболевания, активные медикаменты, последние витальные показатели
    /// </summary>
    /// <param name="id">ID пациента</param>
    /// <returns>Клинический контекст пациента</returns>
    /// <response code="200">Контекст успешно получен</response>
    /// <response code="404">Пациент не найден</response>
    /// <response code="401">Пользователь не авторизован</response>
    [HttpGet("{id}/clinical-context")]
    [ProducesResponseType(typeof(PatientClinicalContextDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetPatientContext(Guid id)
    {
        try
        {
            // Проверяем существование пациента
            var patient = await _context.Patients
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (patient == null)
                return NotFound(new { message = "Пациент не найден", patientId = id });

            // Логируем доступ к персональным данным (FZ-152 compliance)
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            await _auditService.LogPersonalDataAccessAsync(
                userId,
                id,
                "View_ClinicalContext",
                "Medical Care",
                ipAddress);

            // Собираем клинический контекст
            var context = new PatientClinicalContextDto();

            // 1. Базовая информация
            var today = DateTime.Today;
            var age = today.Year - patient.DateOfBirth.Year;
            if (today.DayOfYear < patient.DateOfBirth.DayOfYear) age--;

            context.BasicInfo = new PatientBasicInfoDto
            {
                Id = patient.Id,
                FullName = $"{patient.LastName} {patient.FirstName} {patient.MiddleName ?? ""}".Trim(),
                Age = age,
                BloodType = patient.BloodType,
                Gender = patient.Gender.ToString(),
                DateOfBirth = patient.DateOfBirth
            };

            // 2. Аллергии
            context.Allergies = new PatientAllergiesDto
            {
                Allergies = patient.Allergies,
                AllergiesDetailed = patient.AllergiesDetailed,
                FoodAllergies = patient.FoodAllergies,
                MaterialAllergies = patient.MaterialAllergies,
                DrugIntolerances = patient.DrugIntolerances,
                Contraindications = patient.Contraindications
            };

            // 3. Хронические заболевания (из Diagnoses)
            var chronicDiagnoses = await _context.Diagnoses
                .AsNoTracking()
                .Where(d => d.PatientId == patient.Id && !d.IsDeleted)
                .OrderByDescending(d => d.DiagnosisDate)
                .Take(10)
                .Select(d => new ChronicDiseaseDto
                {
                    ICD10Code = d.ICD10Code ?? "",
                    Description = d.ICD10Description ?? d.DiagnosisType ?? "",
                    DiagnosedDate = d.DiagnosisDate
                })
                .ToListAsync();

            context.ChronicDiseases = chronicDiagnoses;

            // 4. Активные медикаменты
            var activeMedications = await _context.Medications
                .AsNoTracking()
                .Include(m => m.PrescribedByStaff)
                .Where(m => m.PatientId == patient.Id 
                    && !m.IsDeleted 
                    && m.IsActive
                    && (m.EndDate == null || m.EndDate >= DateTime.UtcNow))
                .OrderByDescending(m => m.StartDate)
                .Select(m => new ActiveMedicationDto
                {
                    Id = m.Id,
                    Name = m.Name,
                    Dosage = m.Dosage,
                    Frequency = m.Frequency,
                    Route = m.Route,
                    StartDate = m.StartDate,
                    EndDate = m.EndDate,
                    PrescribedBy = m.PrescribedByStaff != null
                        ? $"{m.PrescribedByStaff.LastName} {m.PrescribedByStaff.FirstName} {m.PrescribedByStaff.MiddleName ?? ""}".Trim()
                        : m.PrescribedBy
                })
                .ToListAsync();

            context.ActiveMedications = activeMedications;

            // 5. Последние витальные показатели (за последние 24 часа)
            var last24Hours = DateTime.UtcNow.AddHours(-24);
            var latestVitals = await _context.ClinicalObservations
                .AsNoTracking()
                .Include(o => o.Encounter)
                .Where(o => !o.IsDeleted
                    && o.Encounter.PatientId == patient.Id
                    && o.Category == "Vitals"
                    && o.EffectiveDateTime >= last24Hours)
                .OrderByDescending(o => o.EffectiveDateTime)
                .FirstOrDefaultAsync();

            if (latestVitals != null)
            {
                try
                {
                    var vitalsValue = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(latestVitals.Value);
                    context.LatestVitals = new LatestVitalsDto
                    {
                        RecordedAt = latestVitals.EffectiveDateTime,
                        BloodPressureSystolic = vitalsValue.TryGetProperty("systolic", out var sys) ? sys.GetInt32() : null,
                        BloodPressureDiastolic = vitalsValue.TryGetProperty("diastolic", out var dia) ? dia.GetInt32() : null,
                        HeartRate = vitalsValue.TryGetProperty("heartRate", out var hr) ? hr.GetInt32() : null,
                        Temperature = vitalsValue.TryGetProperty("temperature", out var temp) ? temp.GetDecimal() : null,
                        RespiratoryRate = vitalsValue.TryGetProperty("respiratoryRate", out var rr) ? rr.GetInt32() : null,
                        SpO2 = vitalsValue.TryGetProperty("spo2", out var spo2) ? spo2.GetInt32() : null,
                        Weight = vitalsValue.TryGetProperty("weight", out var weight) ? weight.GetDouble() : null
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to parse vitals JSON for patient {PatientId}", patient.Id);
                }
            }

            // 6. Последние результаты лабораторных исследований (за последние 7 дней)
            var last7Days = DateTime.UtcNow.AddDays(-7);
            var recentLabResults = await _context.ClinicalObservations
                .AsNoTracking()
                .Include(o => o.Encounter)
                .Where(o => !o.IsDeleted
                    && o.Encounter.PatientId == patient.Id
                    && o.Category == "Lab"
                    && o.EffectiveDateTime >= last7Days)
                .OrderByDescending(o => o.EffectiveDateTime)
                .Take(20)
                .Select(o => new LabResultDto
                {
                    Id = o.Id,
                    TestName = o.DisplayName ?? o.Code,
                    TestCode = o.Code,
                    EffectiveDateTime = o.EffectiveDateTime,
                    Interpretation = o.Interpretation,
                    IsAbnormal = o.Interpretation == "high" || o.Interpretation == "low" || o.Interpretation == "critical"
                })
                .ToListAsync();

            // Парсим Value для каждого результата
            foreach (var labResult in recentLabResults)
            {
                var observation = await _context.ClinicalObservations
                    .AsNoTracking()
                    .FirstOrDefaultAsync(o => o.Id == labResult.Id);
                
                if (observation != null)
                {
                    try
                    {
                        var valueJson = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(observation.Value);
                        if (valueJson.TryGetProperty("value", out var value))
                        {
                            labResult.Value = value.GetRawText();
                        }
                        if (valueJson.TryGetProperty("unit", out var unit))
                        {
                            labResult.Unit = unit.GetString();
                        }
                        if (observation.ReferenceRange != null)
                        {
                            var refRange = System.Text.Json.JsonSerializer.Deserialize<System.Text.Json.JsonElement>(observation.ReferenceRange);
                            if (refRange.TryGetProperty("min", out var min) && refRange.TryGetProperty("max", out var max))
                            {
                                labResult.ReferenceRange = $"{min.GetRawText()}-{max.GetRawText()}";
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to parse lab result JSON for observation {ObservationId}", labResult.Id);
                    }
                }
            }

            context.RecentLabResults = recentLabResults;

            // 7. Активные назначения
            var activeOrders = await _context.ClinicalOrders
                .AsNoTracking()
                .Include(o => o.Encounter)
                .Include(o => o.Drug)
                .Include(o => o.Service)
                .Include(o => o.Executions)
                .Where(o => !o.IsDeleted
                    && o.Encounter.PatientId == patient.Id
                    && (o.Status == Core.Enums.OrderStatus.Ordered || o.Status == Core.Enums.OrderStatus.InProgress)
                    && (o.EndDate == null || o.EndDate >= DateTime.UtcNow))
                .OrderByDescending(o => o.Priority)
                .ThenBy(o => o.StartDate)
                .Take(20)
                .Select(o => new ActiveOrderDto
                {
                    Id = o.Id,
                    Type = o.Type.ToString(),
                    Description = o.Drug != null ? o.Drug.Name : (o.Service != null ? o.Service.Name : o.LabTestName ?? o.Instructions),
                    Instructions = o.Instructions,
                    StartDate = o.StartDate,
                    EndDate = o.EndDate,
                    Priority = o.Priority.ToString(),
                    PendingExecutions = o.Executions.Count(e => !e.IsDeleted && e.Status == Core.Enums.ExecutionStatus.Scheduled)
                })
                .ToListAsync();

            context.ActiveOrders = activeOrders;

            // 8. Последний основной диагноз
            var lastPrimaryDiagnosis = await _context.EncounterDiagnoses
                .AsNoTracking()
                .Include(d => d.Encounter)
                .Where(d => !d.IsDeleted
                    && d.Encounter.PatientId == patient.Id
                    && d.IsPrimary)
                .OrderByDescending(d => d.DiagnosedDate)
                .FirstOrDefaultAsync();

            if (lastPrimaryDiagnosis != null)
            {
                context.LastPrimaryDiagnosis = lastPrimaryDiagnosis.Description;
                context.LastPrimaryDiagnosisICD10 = lastPrimaryDiagnosis.ICD10Code;
            }

            // 9. Критические предупреждения
            var warnings = new List<string>();

            if (context.Allergies.HasCriticalAllergies)
            {
                if (!string.IsNullOrWhiteSpace(context.Allergies.DrugIntolerances))
                    warnings.Add($"⚠️ Непереносимость препаратов: {context.Allergies.DrugIntolerances}");
                if (!string.IsNullOrWhiteSpace(context.Allergies.Allergies))
                    warnings.Add($"⚠️ Аллергии: {context.Allergies.Allergies}");
            }

            // Проверка на аномальные лабораторные результаты
            var criticalLabResults = context.RecentLabResults
                .Where(r => r.IsAbnormal && r.Interpretation == "critical")
                .ToList();

            if (criticalLabResults.Any())
            {
                warnings.Add($"⚠️ Критические лабораторные показатели: {string.Join(", ", criticalLabResults.Select(r => r.TestName))}");
            }

            context.CriticalWarnings = warnings;

            return Ok(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении клинического контекста пациента {PatientId}", id);
            return StatusCode(500, new { message = "Ошибка при получении клинического контекста", error = ex.Message });
        }
    }

    /// <summary>
    /// ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// Получить активный список проблем пациента (Problem List)
    /// </summary>
    [HttpGet("{id}/problem-list")]
    [ProducesResponseType(typeof(List<RehabCenter.Application.DTOs.Clinical.DiagnosisDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetProblemList(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var patient = await _context.Patients
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, cancellationToken);

            if (patient == null)
                return NotFound(new { message = "Пациент не найден", patientId = id });

            // Используем EncounterDiagnosisService для получения списка проблем
            var encounterDiagnosisService = HttpContext.RequestServices.GetRequiredService<IEncounterDiagnosisService>();
            var problems = await encounterDiagnosisService.GetActiveProblemsAsync(id, cancellationToken);

            return Ok(problems);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка проблем пациента {PatientId}", id);
            return StatusCode(500, new { message = "Ошибка при получении списка проблем", error = ex.Message });
        }
    }

    /// <summary>
    /// ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// Добавить проблему в список или обновить существующую
    /// </summary>
    [HttpPost("{id}/problem-list")]
    [ProducesResponseType(typeof(RehabCenter.Application.DTOs.Clinical.DiagnosisDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> AddToProblemList(
        Guid id,
        [FromBody] RehabCenter.Application.DTOs.Clinical.AddProblemToListDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var patient = await _context.Patients
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted, cancellationToken);

            if (patient == null)
                return NotFound(new { message = "Пациент не найден", patientId = id });

            var userId = GetCurrentUserId();
            var encounterDiagnosisService = HttpContext.RequestServices.GetRequiredService<IEncounterDiagnosisService>();
            var problem = await encounterDiagnosisService.AddToProblemListAsync(id, dto, userId, cancellationToken);

            return CreatedAtAction(nameof(GetProblemList), new { id }, problem);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при добавлении проблемы в список для пациента {PatientId}", id);
            return StatusCode(500, new { message = "Ошибка при добавлении проблемы", error = ex.Message });
        }
    }

    /// <summary>
    /// ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// Разрешить проблему (пометить как неактивную)
    /// </summary>
    [HttpPost("problem-list/{problemId}/resolve")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ResolveProblem(
        Guid problemId,
        CancellationToken cancellationToken)
    {
        try
        {
            var userId = GetCurrentUserId();
            var encounterDiagnosisService = HttpContext.RequestServices.GetRequiredService<IEncounterDiagnosisService>();
            var result = await encounterDiagnosisService.ResolveProblemAsync(problemId, userId, cancellationToken);

            return Ok(new { success = result, message = "Проблема разрешена" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Failed to resolve problem {ProblemId}", problemId);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при разрешении проблемы {ProblemId}", problemId);
            return StatusCode(500, new { message = "Ошибка при разрешении проблемы", error = ex.Message });
        }
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;

        if (Guid.TryParse(userIdClaim, out var userId))
            return userId;

        throw new UnauthorizedAccessException("User ID not found in token");
    }

    [HttpGet("{id}/full")]
    public async Task<IActionResult> GetFullDetails(Guid id)
    {
        // Загружаем пациента с основными данными
        var patient = await _context.Patients
            .AsNoTracking()
            .Where(p => p.Id == id && !p.IsDeleted)
            .Select(p => new
            {
                Patient = new
                {
                    p.Id,
                    p.FirstName,
                    p.LastName,
                    p.MiddleName,
                    FullName = $"{p.LastName} {p.FirstName} {p.MiddleName ?? ""}".Trim(),
                    p.DateOfBirth,
                    p.Gender,
                    p.Phone,
                    p.Email,
                    p.Address,
                    p.RegisteredAddress,
                    p.ActualAddress,
                    p.PassportSeries,
                    p.PassportNumber,
                    p.PassportIssuedBy,
                    p.PassportIssueDate,
                    p.PassportSubdivisionCode,
                    p.SNILS,
                    p.MedicalPolicy,
                    p.DisabilityGroup,
                    p.LegalCapacityStatus,
                    p.GuardianFullName,
                    p.GuardianRelation,
                    p.GuardianPhone,
                    p.GuardianPassportSeries,
                    p.GuardianPassportNumber,
                    p.GuardianDecisionBasis,
                    p.GuardianDocumentNumber,
                    p.GuardianDocumentDate,
                    p.BloodType,
                    p.Height,
                    p.Weight,
                    p.MedicalHistory,
                    p.Allergies,
                    p.Contraindications,
                    p.ChronicDiseases,
                    p.CurrentMedications,
                    p.EmergencyContactName,
                    p.EmergencyContactPhone,
                    p.EmergencyContactRelation,
                    p.CreatedAt
                },
                Courses = p.RehabilitationCourses
                    .Where(c => !c.IsDeleted)
                    .Select(c => new
                    {
                        c.Id,
                        c.FormType,
                        c.Status,
                        c.StartDate,
                        c.PlannedEndDate,
                        c.EndDate,
                        c.Diagnosis,
                        c.TreatmentPlan,
                        c.Goals,
                        c.OutcomeNotes,
                        ProgramName = c.RehabProgram != null ? c.RehabProgram.Name : null
                    }),
                ProgressMetrics = p.ProgressMetrics
                    .Where(m => !m.IsDeleted)
                    .OrderByDescending(m => m.MeasurementDate)
                    .Select(m => new
                    {
                        m.Id,
                        m.MeasurementDate,
                        m.MetricType,
                        m.VASScore,
                        m.SixMinuteWalkDistance,
                        m.BarthelIndex,
                        m.FIMScore,
                        m.IsBaseline,
                        m.IsEndline,
                        m.Notes,
                        MeasuredBy = m.MeasuredByStaff != null ? $"{m.MeasuredByStaff.LastName} {m.MeasuredByStaff.FirstName}" : null
                    })
            })
            .FirstOrDefaultAsync();

        if (patient == null)
        {
            // Проверяем, существует ли пациент вообще (включая удаленных)
            var anyPatient = await _context.Patients
                .AsNoTracking()
                .IgnoreQueryFilters()
                .AnyAsync(p => p.Id == id);
            
            if (!anyPatient)
            {
                return NotFound(new { message = "Пациент не найден", patientId = id });
            }
            else
            {
                return NotFound(new { message = "Пациент удален", patientId = id });
            }
        }

        // Загружаем диагнозы отдельно с данными из справочника
        // Используем проекцию напрямую в запросе, чтобы избежать загрузки полей, которых нет в БД
        var processedDiagnoses = await _context.Diagnoses
            .AsNoTracking()
            .Where(d => d.PatientId == id && !d.IsDeleted)
            .Select(d => new
            {
                Id = d.Id,
                ICD10Code = !string.IsNullOrWhiteSpace(d.ICD10Code) ? d.ICD10Code : (d.ICD10Reference != null ? d.ICD10Reference.Code : ""),
                ICD10Description = !string.IsNullOrWhiteSpace(d.ICD10Description) ? d.ICD10Description : (d.ICD10Reference != null ? d.ICD10Reference.Description : ""),
                ICD10ReferenceId = d.ICD10ReferenceId,
                DiagnosisType = d.DiagnosisType ?? "",
                DiagnosisDate = d.DiagnosisDate,
                Notes = d.Notes ?? ""
            })
            .ToListAsync();
        
        // Логируем для отладки
        _logger.LogInformation("GetFullDetails: Processed {Count} diagnoses for patient {PatientId}", processedDiagnoses.Count, id);
        foreach (var diag in processedDiagnoses.Take(3))
        {
            _logger.LogInformation("Diagnosis: ICD10Code={Code}, ICD10Description={Desc}", diag.ICD10Code, diag.ICD10Description);
        }

        var result = new
        {
            patient.Patient,
            Diagnoses = processedDiagnoses,
            patient.Courses,
            patient.ProgressMetrics
        };

        return Ok(result);
    }

    /// <summary>
    /// Создать нового пациента
    /// </summary>
    /// <param name="dto">Данные для создания пациента</param>
    /// <returns>Созданный пациент</returns>
    /// <response code="201">Пациент успешно создан</response>
    /// <response code="400">Неверные данные</response>
    /// <response code="401">Пользователь не авторизован</response>
    /// <response code="403">Недостаточно прав (требуется роль Doctor или выше)</response>
    [HttpPost]
    [Authorize(Policy = "DoctorOrAbove")]
    [ProducesResponseType(typeof(PatientDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Create([FromBody] CreatePatientDto dto)
    {
        try
        {
            var patient = await _patientService.CreateAsync(dto);
            
            // Инвалидируем кэш списков пациентов
            await _cache.InvalidateByTagAsync("patients:list");
            
            // Публикация события через MediatR для инвалидации Redis кэша
            await _mediator.Publish(new PatientCreatedNotification(
                new Core.Events.PatientCreatedEvent(
                    patient.Id,
                    patient.FirstName,
                    patient.LastName,
                    DateTime.UtcNow
                )
            ));
            
            // Публикация события через CAP для асинхронной обработки и распределенных систем
            var userId = Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : (Guid?)null;
            await _capPublisher.PublishAsync("patient.created", new PatientCreatedEvent
            {
                PatientId = patient.Id,
                FirstName = patient.FirstName,
                LastName = patient.LastName,
                MiddleName = patient.MiddleName,
                DateOfBirth = patient.DateOfBirth,
                Email = patient.Email,
                Phone = patient.Phone,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId
            });
            
            _logger.LogInformation("Published patient.created event for PatientId: {PatientId}", patient.Id);
            
            return CreatedAtAction(nameof(GetById), new { id = patient.Id }, patient);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating patient: {Message}", ex.Message);
            _logger.LogError(ex, "Inner exception: {InnerException}", ex.InnerException?.Message);
            _logger.LogError(ex, "Stack trace: {StackTrace}", ex.StackTrace);
            return BadRequest(new { 
                message = ex.Message,
                innerException = ex.InnerException?.Message,
                details = ex.ToString()
            });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> Update(Guid id, [FromBody] PatientDto dto)
    {
        try
        {
            // Получаем текущее состояние пациента для сравнения (FZ-152: логирование изменений полей)
            var oldPatient = await _context.Patients
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
            
            if (oldPatient == null)
            {
                return NotFound();
            }
            
            // Обновляем пациента
            var patient = await _patientService.UpdateAsync(id, dto);
            
            // Сравниваем критические поля и создаем словарь изменений
            var changes = new Dictionary<string, object>();
            
            if (oldPatient.FirstName != dto.FirstName)
                changes["FirstName"] = new { Old = oldPatient.FirstName, New = dto.FirstName };
            
            if (oldPatient.LastName != dto.LastName)
                changes["LastName"] = new { Old = oldPatient.LastName, New = dto.LastName };
            
            if (oldPatient.MiddleName != dto.MiddleName)
                changes["MiddleName"] = new { Old = oldPatient.MiddleName ?? "", New = dto.MiddleName ?? "" };
            
            if (oldPatient.PassportSeries != dto.PassportSeries)
                changes["PassportSeries"] = new { Old = oldPatient.PassportSeries ?? "", New = dto.PassportSeries ?? "" };
            
            if (oldPatient.PassportNumber != dto.PassportNumber)
                changes["PassportNumber"] = new { Old = oldPatient.PassportNumber ?? "", New = dto.PassportNumber ?? "" };
            
            if (oldPatient.Phone != dto.Phone)
                changes["Phone"] = new { Old = oldPatient.Phone ?? "", New = dto.Phone ?? "" };
            
            if (oldPatient.Email != dto.Email)
                changes["Email"] = new { Old = oldPatient.Email ?? "", New = dto.Email ?? "" };
            
            if (oldPatient.SNILS != dto.SNILS)
                changes["SNILS"] = new { Old = oldPatient.SNILS ?? "", New = dto.SNILS ?? "" };
            
            if (oldPatient.MedicalPolicy != dto.MedicalPolicy)
                changes["MedicalPolicy"] = new { Old = oldPatient.MedicalPolicy ?? "", New = dto.MedicalPolicy ?? "" };
            
            // Логируем изменения (FZ-152 compliance)
            if (changes.Count > 0)
            {
                var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
                
                await _auditService.LogActionAsync(
                    userId,
                    "Update",
                    "Patient",
                    id.ToString(),
                    $"Обновление данных пациента: изменено {changes.Count} полей",
                    ipAddress,
                    HttpContext.Request.Headers["User-Agent"].ToString(),
                    changes);
            }
            
            // Инвалидируем кэш конкретного пациента и списков
            await _cache.InvalidateByTagsAsync(new[] { $"patients:{id}", "patients:list" });
            
            // Публикация события через MediatR для инвалидации Redis кэша
            await _mediator.Publish(new PatientUpdatedNotification(patient.Id, DateTime.UtcNow));
            
            // Публикация события через CAP для асинхронной обработки
            var userIdGuid = Guid.TryParse(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : (Guid?)null;
            await _capPublisher.PublishAsync("patient.updated", new PatientUpdatedEvent
            {
                PatientId = patient.Id,
                Email = patient.Email,
                Phone = patient.Phone,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = userIdGuid
            });
            
            _logger.LogInformation("Published patient.updated event for PatientId: {PatientId}", patient.Id);
            
            return Ok(patient);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating patient {PatientId}", id);
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            // Получаем данные пациента перед удалением для события
            var patient = await _context.Patients
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);
            
            if (patient == null)
                return NotFound();
            
            var fullName = $"{patient.LastName} {patient.FirstName} {patient.MiddleName ?? ""}".Trim();
            
            await _patientService.DeleteAsync(id);
            
            // Инвалидируем кэш конкретного пациента и списков
            await _cache.InvalidateByTagsAsync(new[] { $"patients:{id}", "patients:list" });
            
            // Публикация события через MediatR для инвалидации Redis кэша
            await _mediator.Publish(new PatientDeletedNotification(id, fullName, DateTime.UtcNow));
            
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    // Диагнозы
    [HttpGet("{id}/diagnoses")]
    public async Task<IActionResult> GetDiagnoses(Guid id)
    {
        var diagnoses = await _context.Diagnoses
            .AsNoTracking()
            .Where(d => d.PatientId == id && !d.IsDeleted)
            .OrderByDescending(d => d.DiagnosisDate)
            .Select(d => new
            {
                d.Id,
                d.ICD10Code,
                d.ICD10Description,
                ICD10ReferenceCode = d.ICD10Reference != null ? d.ICD10Reference.Code : null,
                ICD10ReferenceDescription = d.ICD10Reference != null ? d.ICD10Reference.Description : null,
                d.DiagnosisType,
                d.DiagnosisDate,
                d.Notes
            })
            .ToListAsync();
        
        // Обрабатываем данные в памяти для использования данных из справочника
        var result = diagnoses.Select(d => new
        {
            d.Id,
            // Используем код из справочника, если основной код пустой
            ICD10Code = !string.IsNullOrEmpty(d.ICD10Code) ? d.ICD10Code : (d.ICD10ReferenceCode ?? string.Empty),
            // Используем описание из справочника, если основное описание пустое
            ICD10Description = !string.IsNullOrEmpty(d.ICD10Description) ? d.ICD10Description : (d.ICD10ReferenceDescription ?? string.Empty),
            ICD10Reference = !string.IsNullOrEmpty(d.ICD10ReferenceCode) ? new { Code = d.ICD10ReferenceCode, Description = d.ICD10ReferenceDescription } : null,
            d.DiagnosisType,
            d.DiagnosisDate,
            d.Notes
        }).ToList();

        return Ok(result);
    }

    [HttpPost("{id}/diagnoses")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> AddDiagnosis(Guid id, [FromBody] CreateDiagnosisDto dto)
    {
        var patient = await _context.Patients.FindAsync(id);
        if (patient == null || patient.IsDeleted)
            return NotFound();

        // Если передан ICD10ReferenceId, используем его, иначе ищем по коду
        Core.Entities.ICD10Code? icd10Ref = null;
        if (dto.ICD10ReferenceId.HasValue)
        {
            // Используем переданный ID из справочника
            icd10Ref = await _context.ICD10Codes
                .FirstOrDefaultAsync(c => c.Id == dto.ICD10ReferenceId.Value && !c.IsDeleted);
        }
        else if (!string.IsNullOrEmpty(dto.ICD10Code))
        {
            // Ищем по коду, если ID не передан
            icd10Ref = await _context.ICD10Codes
                .FirstOrDefaultAsync(c => c.Code == dto.ICD10Code && !c.IsDeleted);
        }

        var diagnosis = new Core.Entities.Diagnosis
        {
            PatientId = id,
            // Если передан ID справочника, используем данные из него, иначе из DTO
            ICD10Code = !string.IsNullOrEmpty(dto.ICD10Code) ? dto.ICD10Code : (icd10Ref?.Code ?? string.Empty),
            ICD10Description = !string.IsNullOrEmpty(dto.ICD10Description) ? dto.ICD10Description : (icd10Ref?.Description ?? string.Empty),
            DiagnosisType = dto.DiagnosisType,
            DiagnosisDate = dto.DiagnosisDate,
            Notes = dto.Notes ?? string.Empty,
            ICD10ReferenceId = icd10Ref?.Id // Устанавливаем связь со справочником
        };

        _context.Diagnoses.Add(diagnosis);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetDiagnoses), new { id }, diagnosis);
    }

    [HttpPut("{patientId}/diagnoses/{diagnosisId}")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> UpdateDiagnosis(Guid patientId, Guid diagnosisId, [FromBody] CreateDiagnosisDto dto)
    {
        var patient = await _context.Patients.FindAsync(patientId);
        if (patient == null || patient.IsDeleted)
            return NotFound(new { message = "Пациент не найден" });

        var diagnosis = await _context.Diagnoses
            .FirstOrDefaultAsync(d => d.Id == diagnosisId && d.PatientId == patientId && !d.IsDeleted);
        
        if (diagnosis == null)
            return NotFound(new { message = "Диагноз не найден" });

        // Если передан ICD10ReferenceId, используем его, иначе ищем по коду
        Core.Entities.ICD10Code? icd10Ref = null;
        if (dto.ICD10ReferenceId.HasValue)
        {
            icd10Ref = await _context.ICD10Codes
                .FirstOrDefaultAsync(c => c.Id == dto.ICD10ReferenceId.Value && !c.IsDeleted);
        }
        else if (!string.IsNullOrEmpty(dto.ICD10Code))
        {
            icd10Ref = await _context.ICD10Codes
                .FirstOrDefaultAsync(c => c.Code == dto.ICD10Code && !c.IsDeleted);
        }

        // Обновляем поля диагноза
        diagnosis.ICD10Code = dto.ICD10Code;
        diagnosis.ICD10Description = dto.ICD10Description ?? icd10Ref?.Description ?? string.Empty;
        diagnosis.DiagnosisType = dto.DiagnosisType;
        diagnosis.DiagnosisDate = dto.DiagnosisDate;
        diagnosis.Notes = dto.Notes ?? string.Empty;
        diagnosis.ICD10ReferenceId = icd10Ref?.Id;

        await _context.SaveChangesAsync();

        return Ok(diagnosis);
    }

    [HttpDelete("{patientId}/diagnoses/{diagnosisId}")]
    [Authorize(Policy = "DoctorOrAbove")]
    public async Task<IActionResult> DeleteDiagnosis(Guid patientId, Guid diagnosisId)
    {
        var patient = await _context.Patients.FindAsync(patientId);
        if (patient == null || patient.IsDeleted)
            return NotFound(new { message = "Пациент не найден" });

        var diagnosis = await _context.Diagnoses
            .FirstOrDefaultAsync(d => d.Id == diagnosisId && d.PatientId == patientId && !d.IsDeleted);
        
        if (diagnosis == null)
            return NotFound(new { message = "Диагноз не найден" });

        diagnosis.IsDeleted = true;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    // Метрики прогресса
    [HttpGet("{id}/metrics")]
    public async Task<IActionResult> GetProgressMetrics(Guid id)
    {
        var metrics = await _context.ProgressMetrics
            .AsNoTracking()
            .Where(m => m.PatientId == id && !m.IsDeleted)
            .OrderByDescending(m => m.MeasurementDate)
            .Select(m => new
            {
                m.Id,
                m.MeasurementDate,
                m.MetricType,
                m.VASScore,
                m.SixMinuteWalkDistance,
                m.BarthelIndex,
                m.FIMScore,
                m.IsBaseline,
                m.IsEndline,
                m.Notes,
                MeasuredBy = m.MeasuredByStaff != null ? $"{m.MeasuredByStaff.LastName} {m.MeasuredByStaff.FirstName}" : null
            })
            .ToListAsync();

        return Ok(metrics);
    }

    [HttpPost("{id}/metrics")]
    [Authorize(Policy = "StaffOnly")]
    public async Task<IActionResult> AddProgressMetric(Guid id, [FromBody] CreateProgressMetricDto dto)
    {
        var patient = await _context.Patients.FindAsync(id);
        if (patient == null || patient.IsDeleted)
            return NotFound();

        var metric = new Core.Entities.ProgressMetric
        {
            PatientId = id,
            CourseId = dto.CourseId,
            MeasurementDate = dto.MeasurementDate,
            MetricType = dto.MetricType,
            VASScore = dto.VASScore,
            SixMinuteWalkDistance = dto.SixMinuteWalkDistance,
            BarthelIndex = dto.BarthelIndex,
            FIMScore = dto.FIMScore,
            IsBaseline = dto.IsBaseline,
            IsEndline = dto.IsEndline,
            Notes = dto.Notes,
            MeasuredByStaffId = dto.MeasuredByStaffId
        };

        _context.ProgressMetrics.Add(metric);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetProgressMetrics), new { id }, metric);
    }
}

// DTOs для операций
public class CreateDiagnosisDto
{
    public string ICD10Code { get; set; } = string.Empty;
    public string ICD10Description { get; set; } = string.Empty;
    public Guid? ICD10ReferenceId { get; set; } // ID из справочника МКБ-10 для связи
    public string DiagnosisType { get; set; } = string.Empty;
    public DateTime DiagnosisDate { get; set; }
    public string? Notes { get; set; }
}

public class CreateProgressMetricDto
{
    public Guid? CourseId { get; set; }
    public DateTime MeasurementDate { get; set; }
    public string MetricType { get; set; } = string.Empty;
    public double? VASScore { get; set; }
    public double? SixMinuteWalkDistance { get; set; }
    public int? BarthelIndex { get; set; }
    public int? FIMScore { get; set; }
    public bool IsBaseline { get; set; }
    public bool IsEndline { get; set; }
    public string? Notes { get; set; }
    public Guid? MeasuredByStaffId { get; set; }
}
