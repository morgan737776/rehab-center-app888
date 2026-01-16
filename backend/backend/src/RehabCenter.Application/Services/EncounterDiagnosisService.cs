using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с диагнозами в рамках Encounter
/// </summary>
public class EncounterDiagnosisService : IEncounterDiagnosisService
{
    private readonly RehabCenterDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<EncounterDiagnosisService> _logger;
    private readonly IAuditService _auditService;

    public EncounterDiagnosisService(
        RehabCenterDbContext context,
        IMapper mapper,
        ILogger<EncounterDiagnosisService> logger,
        IAuditService auditService)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<EncounterDiagnosisDto> CreateAsync(CreateEncounterDiagnosisDto dto, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        // Валидация: проверяем существование Encounter
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == dto.EncounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new InvalidOperationException($"Encounter with ID {dto.EncounterId} not found");

        // Валидация: нельзя создавать диагноз для подписанного Encounter
        if (encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot create diagnosis for signed Encounter.");

        // Валидация: проверяем существование МКБ-10 кода (опционально)
        if (!string.IsNullOrEmpty(dto.ICD10Code))
        {
            var icd10Code = await _context.ICD10Codes
                .FirstOrDefaultAsync(c => c.Code == dto.ICD10Code && !c.IsDeleted, cancellationToken);

            // Предупреждение, но не ошибка, если код не найден
            if (icd10Code == null)
                _logger.LogWarning("ICD-10 code {Code} not found in dictionary", dto.ICD10Code);
        }

        // Если устанавливается основной диагноз, снимаем основной статус с других диагнозов
        if (dto.IsPrimary)
        {
            var existingPrimary = await _context.EncounterDiagnoses
                .Where(d => d.EncounterId == dto.EncounterId && d.IsPrimary && !d.IsDeleted)
                .ToListAsync(cancellationToken);

            foreach (var primary in existingPrimary)
            {
                primary.IsPrimary = false;
            }
        }

        // ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
        // Если ParentDiagnosisId указан, связываем с существующей проблемой
        if (dto.ParentDiagnosisId.HasValue)
        {
            var parentDiagnosis = await _context.Diagnoses
                .FirstOrDefaultAsync(d => d.Id == dto.ParentDiagnosisId.Value && 
                                         d.PatientId == encounter.PatientId && 
                                         !d.IsDeleted, cancellationToken);
            
            if (parentDiagnosis == null)
                throw new InvalidOperationException($"Parent Diagnosis with ID {dto.ParentDiagnosisId.Value} not found for this patient");
        }

        var diagnosis = new EncounterDiagnosis
        {
            EncounterId = dto.EncounterId,
            ICD10Code = dto.ICD10Code,
            Description = dto.Description,
            Type = dto.Type,
            Status = dto.Status,
            IsPrimary = dto.IsPrimary,
            DiagnosedDate = DateTime.UtcNow,
            DiagnosedByStaffId = dto.DiagnosedByStaffId ?? currentUserId,
            ParentDiagnosisId = dto.ParentDiagnosisId,
            AddToProblemList = dto.AddToProblemList,
            CreatedAt = DateTime.UtcNow
        };

        await _context.EncounterDiagnoses.AddAsync(diagnosis, cancellationToken);
        
        // ⭐ ПРОБЛЕМНЫЙ СПИСОК: Если AddToProblemList = true, создаем/обновляем запись в списке проблем
        if (dto.AddToProblemList)
        {
            // Загружаем Encounter с Patient для получения PatientId
            var encounterWithPatient = await _context.Encounters
                .Include(e => e.Patient)
                .FirstOrDefaultAsync(e => e.Id == dto.EncounterId, cancellationToken);

            if (encounterWithPatient != null)
            {
                // Проверяем, существует ли уже такая проблема у пациента
                var existingProblem = await _context.Diagnoses
                    .FirstOrDefaultAsync(d => 
                        d.PatientId == encounterWithPatient.PatientId && 
                        d.ICD10Code == dto.ICD10Code &&
                        d.IsChronic &&
                        d.IsActive &&
                        !d.IsDeleted,
                        cancellationToken);

                Diagnosis? problemListEntry = null;

                if (existingProblem == null)
                {
                    // Создаем новую запись в списке проблем
                    problemListEntry = new Diagnosis
                    {
                        PatientId = encounterWithPatient.PatientId,
                        ICD10Code = dto.ICD10Code,
                        ICD10Description = dto.Description,
                        DiagnosisType = "Chronic",
                        IsChronic = true,
                        IsActive = true,
                        DiagnosisDate = DateTime.UtcNow, // Всегда устанавливаем текущую дату
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    _context.Diagnoses.Add(problemListEntry);
                    await _context.SaveChangesAsync(cancellationToken); // Сохраняем, чтобы получить ID
                    
                    _logger.LogInformation(
                        "Created new Problem List entry {ProblemId} for Patient {PatientId}, ICD10: {ICD10Code}",
                        problemListEntry.Id, encounterWithPatient.PatientId, dto.ICD10Code);
                }
                else
                {
                    problemListEntry = existingProblem;
                    // Обновляем дату последнего использования и описание (если изменилось)
                    existingProblem.UpdatedAt = DateTime.UtcNow;
                    if (!string.IsNullOrEmpty(dto.Description) && existingProblem.ICD10Description != dto.Description)
                    {
                        existingProblem.ICD10Description = dto.Description;
                    }
                    await _context.SaveChangesAsync(cancellationToken);
                    
                    _logger.LogInformation(
                        "Updated existing Problem List entry {ProblemId} for Patient {PatientId}, ICD10: {ICD10Code}",
                        existingProblem.Id, encounterWithPatient.PatientId, dto.ICD10Code);
                }

                // Связываем EncounterDiagnosis с Problem List
                diagnosis.ParentDiagnosisId = problemListEntry.Id;
            }
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("EncounterDiagnosis {DiagnosisId} created for Encounter {EncounterId} by User {UserId}",
            diagnosis.Id, diagnosis.EncounterId, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Create",
            entityType: nameof(EncounterDiagnosis),
            entityId: diagnosis.Id.ToString(),
            description: $"Created diagnosis {dto.ICD10Code}: {dto.Description}",
            cancellationToken: cancellationToken);

        // Получаем созданный диагноз с навигационными свойствами
        var createdDiagnosis = await _context.EncounterDiagnoses
            .Include(d => d.DiagnosedByStaff)
            .Include(d => d.Encounter)
            .Include(d => d.ParentDiagnosis)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == diagnosis.Id, cancellationToken);

        return _mapper.Map<EncounterDiagnosisDto>(createdDiagnosis);
    }

    public async Task<EncounterDiagnosisDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var diagnosis = await _context.EncounterDiagnoses
            .Include(d => d.DiagnosedByStaff)
            .Include(d => d.Encounter)
            .Include(d => d.ParentDiagnosis)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted, cancellationToken);

        if (diagnosis == null)
            return null;

        var dto = _mapper.Map<EncounterDiagnosisDto>(diagnosis);
        
        // Загружаем описание МКБ-10 вручную
        if (!string.IsNullOrEmpty(diagnosis.ICD10Code))
        {
            var icd10 = await _context.ICD10Codes
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Code == diagnosis.ICD10Code && !c.IsDeleted, cancellationToken);
            
            if (icd10 != null)
            {
                dto.ICD10Description = icd10.Description;
            }
        }

        return dto;
    }

    public async Task<IEnumerable<EncounterDiagnosisDto>> GetByEncounterIdAsync(Guid encounterId, CancellationToken cancellationToken = default)
    {
        var diagnoses = await _context.EncounterDiagnoses
            .Include(d => d.DiagnosedByStaff)
            .Include(d => d.ParentDiagnosis)
            .AsNoTracking()
            .Where(d => d.EncounterId == encounterId && !d.IsDeleted)
            .OrderByDescending(d => d.IsPrimary) // Основной диагноз первый
            .ThenBy(d => d.DiagnosedDate)
            .ToListAsync(cancellationToken);

        // Загружаем описания МКБ-10 для всех диагнозов
        var icd10Codes = diagnoses
            .Select(d => d.ICD10Code)
            .Where(code => !string.IsNullOrEmpty(code))
            .Distinct()
            .ToList();

        var icd10Descriptions = await _context.ICD10Codes
            .AsNoTracking()
            .Where(c => icd10Codes.Contains(c.Code) && !c.IsDeleted)
            .ToDictionaryAsync(c => c.Code, cancellationToken);

        var dtos = diagnoses.Select(d =>
        {
            var dto = _mapper.Map<EncounterDiagnosisDto>(d);
            // Заполняем описание МКБ-10, если найдено
            if (icd10Descriptions.TryGetValue(d.ICD10Code, out var icd10))
            {
                dto.ICD10Description = icd10.Description;
            }
            return dto;
        }).ToList();

        return dtos;
    }

    public async Task<EncounterDiagnosisDto> UpdateAsync(Guid id, UpdateEncounterDiagnosisDto dto, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var diagnosis = await _context.EncounterDiagnoses
            .Include(d => d.Encounter)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted, cancellationToken);

        if (diagnosis == null)
            throw new KeyNotFoundException($"EncounterDiagnosis with ID {id} not found");

        // Нельзя изменять диагноз для подписанного Encounter
        if (diagnosis.Encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot modify diagnosis for signed Encounter.");

        // Обновляем поля
        if (dto.Description != null)
            diagnosis.Description = dto.Description;

        if (dto.Status.HasValue)
            diagnosis.Status = dto.Status.Value;

        // Если устанавливается основной диагноз, снимаем основной статус с других диагнозов
        if (dto.IsPrimary.HasValue && dto.IsPrimary.Value)
        {
            var existingPrimary = await _context.EncounterDiagnoses
                .Where(d => d.EncounterId == diagnosis.EncounterId && d.Id != id && d.IsPrimary && !d.IsDeleted)
                .ToListAsync(cancellationToken);

            foreach (var primary in existingPrimary)
            {
                primary.IsPrimary = false;
            }

            diagnosis.IsPrimary = true;
        }
        else if (dto.IsPrimary.HasValue && !dto.IsPrimary.Value)
        {
            diagnosis.IsPrimary = false;
        }

        diagnosis.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("EncounterDiagnosis {DiagnosisId} updated by User {UserId}",
            diagnosis.Id, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Update",
            entityType: nameof(EncounterDiagnosis),
            entityId: diagnosis.Id.ToString(),
            description: $"Updated diagnosis: Status={dto.Status}, IsPrimary={dto.IsPrimary}",
            cancellationToken: cancellationToken);

        // Получаем обновленный диагноз
        var updatedDiagnosis = await _context.EncounterDiagnoses
            .Include(d => d.DiagnosedByStaff)
            .Include(d => d.Encounter)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == diagnosis.Id, cancellationToken);

        return _mapper.Map<EncounterDiagnosisDto>(updatedDiagnosis!);
    }

    public async Task<bool> DeleteAsync(Guid id, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var diagnosis = await _context.EncounterDiagnoses
            .Include(d => d.Encounter)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted, cancellationToken);

        if (diagnosis == null)
            throw new KeyNotFoundException($"EncounterDiagnosis with ID {id} not found");

        // Нельзя удалять диагноз для подписанного Encounter
        if (diagnosis.Encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot delete diagnosis for signed Encounter.");

        diagnosis.IsDeleted = true;
        diagnosis.DeletedAt = DateTime.UtcNow;
        diagnosis.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("EncounterDiagnosis {DiagnosisId} deleted by User {UserId}",
            diagnosis.Id, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Delete",
            entityType: nameof(EncounterDiagnosis),
            entityId: diagnosis.Id.ToString(),
            description: $"Deleted diagnosis {diagnosis.ICD10Code}: {diagnosis.Description}",
            cancellationToken: cancellationToken);

        return true;
    }

    public async Task<EncounterDiagnosisDto> SetPrimaryAsync(Guid id, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var diagnosis = await _context.EncounterDiagnoses
            .Include(d => d.Encounter)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted, cancellationToken);

        if (diagnosis == null)
            throw new KeyNotFoundException($"EncounterDiagnosis with ID {id} not found");

        // Нельзя изменять диагноз для подписанного Encounter
        if (diagnosis.Encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot modify diagnosis for signed Encounter.");

        // Снимаем основной статус с других диагнозов этого Encounter
        var existingPrimary = await _context.EncounterDiagnoses
            .Where(d => d.EncounterId == diagnosis.EncounterId && d.Id != id && d.IsPrimary && !d.IsDeleted)
            .ToListAsync(cancellationToken);

        foreach (var primary in existingPrimary)
        {
            primary.IsPrimary = false;
        }

        diagnosis.IsPrimary = true;
        diagnosis.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("EncounterDiagnosis {DiagnosisId} set as primary by User {UserId}",
            diagnosis.Id, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "SetPrimary",
            entityType: nameof(EncounterDiagnosis),
            entityId: diagnosis.Id.ToString(),
            description: $"Set diagnosis {diagnosis.ICD10Code} as primary",
            cancellationToken: cancellationToken);

        // Получаем обновленный диагноз
        var updatedDiagnosis = await _context.EncounterDiagnoses
            .Include(d => d.DiagnosedByStaff)
            .Include(d => d.Encounter)
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == diagnosis.Id, cancellationToken);

        return _mapper.Map<EncounterDiagnosisDto>(updatedDiagnosis!);
    }

    /// <summary>
    /// ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// Получить активный список проблем пациента (Problem List)
    /// </summary>
    public async Task<List<DiagnosisDto>> GetActiveProblemsAsync(
        Guid patientId, 
        CancellationToken cancellationToken = default)
    {
        var problems = await _context.Diagnoses
            .Where(d => 
                d.PatientId == patientId &&
                d.IsChronic &&
                d.IsActive &&
                d.ResolvedDate == null &&
                !d.IsDeleted)
            .OrderByDescending(d => d.DiagnosisDate)
            .ThenByDescending(d => d.UpdatedAt)
            .Select(d => new DiagnosisDto
            {
                Id = d.Id,
                PatientId = d.PatientId,
                ICD10Code = d.ICD10Code,
                ICD10Description = d.ICD10Description,
                DiagnosisType = d.DiagnosisType,
                DiagnosisDate = d.DiagnosisDate,
                Notes = d.Notes,
                IsChronic = d.IsChronic,
                IsActive = d.IsActive,
                ResolvedDate = d.ResolvedDate,
                CreatedAt = d.CreatedAt,
                UpdatedAt = d.UpdatedAt
            })
            .ToListAsync(cancellationToken);

        _logger.LogInformation(
            "Retrieved {Count} active problems for Patient {PatientId}",
            problems.Count, patientId);

        return problems;
    }

    /// <summary>
    /// ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// Добавить проблему в список или обновить существующую
    /// </summary>
    public async Task<DiagnosisDto> AddToProblemListAsync(
        Guid patientId,
        AddProblemToListDto dto,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        // Проверяем существование пациента
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == patientId && !p.IsDeleted, cancellationToken);

        if (patient == null)
            throw new KeyNotFoundException($"Patient with ID {patientId} not found");

        // Проверяем, существует ли уже такая проблема
        var existingProblem = await _context.Diagnoses
            .FirstOrDefaultAsync(d => 
                d.PatientId == patientId && 
                d.ICD10Code == dto.ICD10Code &&
                d.IsChronic &&
                d.IsActive &&
                !d.IsDeleted,
                cancellationToken);

        Diagnosis problem;

        if (existingProblem == null)
        {
            // Создаем новую запись в списке проблем
            problem = new Diagnosis
            {
                PatientId = patientId,
                ICD10Code = dto.ICD10Code,
                ICD10Description = dto.Description ?? dto.ICD10Code,
                DiagnosisType = "Chronic",
                IsChronic = true,
                IsActive = true,
                DiagnosisDate = dto.DiagnosisDate ?? DateTime.UtcNow,
                Notes = dto.Notes,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.Diagnoses.Add(problem);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Added new problem to Problem List: {ProblemId} for Patient {PatientId}, ICD10: {ICD10Code}",
                problem.Id, patientId, dto.ICD10Code);
        }
        else
        {
            // Обновляем существующую проблему
            problem = existingProblem;
            existingProblem.UpdatedAt = DateTime.UtcNow;
            if (!string.IsNullOrEmpty(dto.Description))
                existingProblem.ICD10Description = dto.Description;
            if (!string.IsNullOrEmpty(dto.Notes))
                existingProblem.Notes = dto.Notes;

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Updated existing problem in Problem List: {ProblemId} for Patient {PatientId}",
                problem.Id, patientId);
        }

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: existingProblem == null ? "AddToProblemList" : "UpdateProblemList",
            entityType: nameof(Diagnosis),
            entityId: problem.Id.ToString(),
            description: $"Problem List entry: {dto.ICD10Code} - {dto.Description}",
            cancellationToken: cancellationToken);

        return new DiagnosisDto
        {
            Id = problem.Id,
            PatientId = problem.PatientId,
            ICD10Code = problem.ICD10Code,
            ICD10Description = problem.ICD10Description,
            DiagnosisType = problem.DiagnosisType,
            DiagnosisDate = problem.DiagnosisDate,
            Notes = problem.Notes,
            IsChronic = problem.IsChronic,
            IsActive = problem.IsActive,
            ResolvedDate = problem.ResolvedDate,
            CreatedAt = problem.CreatedAt,
            UpdatedAt = problem.UpdatedAt
        };
    }

    /// <summary>
    /// ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// Разрешить проблему (пометить как неактивную)
    /// </summary>
    public async Task<bool> ResolveProblemAsync(
        Guid problemId,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var problem = await _context.Diagnoses
            .FirstOrDefaultAsync(d => d.Id == problemId && !d.IsDeleted, cancellationToken);

        if (problem == null)
            throw new KeyNotFoundException($"Problem with ID {problemId} not found");

        if (!problem.IsChronic)
            throw new InvalidOperationException("Only chronic problems can be resolved");

        problem.IsActive = false;
        problem.ResolvedDate = DateTime.UtcNow;
        problem.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Resolved problem {ProblemId} for Patient {PatientId}",
            problem.Id, problem.PatientId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "ResolveProblem",
            entityType: nameof(Diagnosis),
            entityId: problem.Id.ToString(),
            description: $"Resolved problem: {problem.ICD10Code} - {problem.ICD10Description}",
            cancellationToken: cancellationToken);

        return true;
    }
}

