using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using DotNetCore.CAP;
using RehabCenter.Application.Events;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с клиническими документами
/// Включает версионирование, автоматическое извлечение ключевых полей из JSONB, подписание
/// </summary>
public class ClinicalDocumentService : IClinicalDocumentService
{
    private readonly RehabCenterDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<ClinicalDocumentService> _logger;
    private readonly IAuditService _auditService;
    private readonly IDigitalSignatureService _digitalSignatureService;
    private readonly ICapPublisher? _capPublisher;
    private readonly IEncounterService? _encounterService;
    private readonly IClinicalRulesService? _clinicalRulesService;

    public ClinicalDocumentService(
        RehabCenterDbContext context,
        IMapper mapper,
        ILogger<ClinicalDocumentService> logger,
        IAuditService auditService,
        IDigitalSignatureService digitalSignatureService,
        ICapPublisher? capPublisher = null,
        IEncounterService? encounterService = null,
        IClinicalRulesService? clinicalRulesService = null)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
        _auditService = auditService;
        _digitalSignatureService = digitalSignatureService;
        _capPublisher = capPublisher;
        _encounterService = encounterService;
        _clinicalRulesService = clinicalRulesService;
    }

    public async Task<ClinicalDocumentDto> CreateAsync(CreateClinicalDocumentDto dto, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        // Валидация: проверяем существование Encounter
        var encounter = await _context.Encounters
            .Include(e => e.Patient)
            .FirstOrDefaultAsync(e => e.Id == dto.EncounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new InvalidOperationException($"Encounter with ID {dto.EncounterId} not found");

        // Валидация: проверяем существование врача
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.Id == dto.StaffId && !s.IsDeleted, cancellationToken);

        if (staff == null)
            throw new InvalidOperationException($"Staff with ID {dto.StaffId} not found");

        // Валидация: нельзя создавать документ для подписанного Encounter
        if (encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot create document for signed Encounter.");

        // Парсим JSON для извлечения ключевых полей
        JsonElement? structuredDataElement = null;
        try
        {
            structuredDataElement = JsonSerializer.Deserialize<JsonElement>(dto.StructuredData);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Invalid JSON in StructuredData: {ex.Message}", ex);
        }

        var document = new ClinicalDocument
        {
            EncounterId = dto.EncounterId,
            StaffId = dto.StaffId,
            Title = dto.Title,
            TemplateId = dto.TemplateId,
            DocumentType = dto.DocumentType,
            ExaminationDate = dto.ExaminationDate,
            StructuredData = dto.StructuredData,
            TextContent = dto.TextContent,
            CreatedByStaffId = currentUserId,
            CreatedAt = DateTime.UtcNow,
            VersionNumber = 1,
            IsCurrentVersion = true,
            IsSigned = false
        };

        // ⭐ АВТОМАТИЧЕСКОЕ ИЗВЛЕЧЕНИЕ КЛЮЧЕВЫХ ПОЛЕЙ ИЗ JSONB
        ExtractKeyFieldsFromJson(structuredDataElement!.Value, document);

        // ⭐ БИЗНЕС-ЛОГИКА: Автоматическое подтягивание свежих анализов (Data Pull)
        // Если это Progress Note, автоматически добавляем новые результаты анализов за последние 24 часа
        if (document.DocumentType == ClinicalDocumentType.ProgressNote || 
            document.DocumentType == ClinicalDocumentType.SOAPNote)
        {
            await PullRecentLabResultsIntoDocumentAsync(document, encounter.PatientId, cancellationToken);
        }

        await _context.ClinicalDocuments.AddAsync(document, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("ClinicalDocument {DocumentId} created for Encounter {EncounterId} by User {UserId}",
            document.Id, document.EncounterId, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Create",
            entityType: nameof(ClinicalDocument),
            entityId: document.Id.ToString(),
            description: $"Created document {document.Title} for encounter {encounter.Id}",
            cancellationToken: cancellationToken);

        // Получаем созданный документ с навигационными свойствами
        var createdDocument = await _context.ClinicalDocuments
            .Include(d => d.Staff)
            .Include(d => d.Encounter)
            .FirstOrDefaultAsync(d => d.Id == document.Id, cancellationToken);

        return _mapper.Map<ClinicalDocumentDto>(createdDocument);
    }

    public async Task<ClinicalDocumentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var document = await _context.ClinicalDocuments
            .Include(d => d.Staff)
            .Include(d => d.SignedByStaff)
            .Include(d => d.Encounter)
                .ThenInclude(e => e.Patient)
            .AsNoTracking()
            .Where(d => d.Id == id && !d.IsDeleted)
            .OrderByDescending(d => d.VersionNumber)
            .FirstOrDefaultAsync(cancellationToken);

        return document == null ? null : _mapper.Map<ClinicalDocumentDto>(document);
    }

    public async Task<IEnumerable<ClinicalDocumentDto>> GetByEncounterIdAsync(Guid encounterId, CancellationToken cancellationToken = default)
    {
        var documents = await _context.ClinicalDocuments
            .Include(d => d.Staff)
            .Include(d => d.SignedByStaff)
            .AsNoTracking()
            .Where(d => d.EncounterId == encounterId && !d.IsDeleted && d.IsCurrentVersion)
            .OrderByDescending(d => d.ExaminationDate)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<ClinicalDocumentDto>>(documents);
    }

    public async Task<ClinicalDocumentDto?> GetCurrentVersionAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        var document = await _context.ClinicalDocuments
            .Include(d => d.Staff)
            .Include(d => d.SignedByStaff)
            .Include(d => d.Encounter)
                .ThenInclude(e => e.Patient)
            .AsNoTracking()
            .Where(d => d.Id == documentId && !d.IsDeleted && d.IsCurrentVersion)
            .FirstOrDefaultAsync(cancellationToken);

        return document == null ? null : _mapper.Map<ClinicalDocumentDto>(document);
    }

    public async Task<IEnumerable<ClinicalDocumentDto>> GetVersionsAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        // Находим исходный документ
        var originalDocument = await _context.ClinicalDocuments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && !d.IsDeleted, cancellationToken);

        if (originalDocument == null)
            return Enumerable.Empty<ClinicalDocumentDto>();

        // Находим все версии через цепочку PreviousVersionId
        var allVersions = new List<ClinicalDocument>();
        var current = originalDocument;

        // Идем назад по цепочке версий
        while (current != null)
        {
            allVersions.Insert(0, current);
            if (current.PreviousVersionId == null)
                break;

            current = await _context.ClinicalDocuments
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.Id == current.PreviousVersionId && !d.IsDeleted, cancellationToken);
        }

        // Идем вперед по цепочке версий
        current = originalDocument;
        while (true)
        {
            var nextVersion = await _context.ClinicalDocuments
                .AsNoTracking()
                .FirstOrDefaultAsync(d => d.PreviousVersionId == current.Id && !d.IsDeleted, cancellationToken);

            if (nextVersion == null)
                break;

            allVersions.Add(nextVersion);
            current = nextVersion;
        }

        var documentsWithDetails = await _context.ClinicalDocuments
            .Include(d => d.Staff)
            .Include(d => d.SignedByStaff)
            .Where(d => allVersions.Select(v => v.Id).Contains(d.Id))
            .AsNoTracking()
            .OrderBy(d => d.VersionNumber)
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<ClinicalDocumentDto>>(documentsWithDetails);
    }

    public async Task<ClinicalDocumentDto> UpdateAsync(Guid id, UpdateClinicalDocumentDto dto, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var currentVersion = await _context.ClinicalDocuments
            .Include(d => d.Encounter)
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted && d.IsCurrentVersion, cancellationToken);

        if (currentVersion == null)
            throw new KeyNotFoundException($"ClinicalDocument with ID {id} not found or not current version");

        // Нельзя изменять подписанный документ
        if (currentVersion.IsSigned)
            throw new InvalidOperationException("Cannot modify signed document. Create addendum instead.");

        // Нельзя изменять документ для подписанного Encounter
        if (currentVersion.Encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot modify document for signed Encounter.");

        // Создаем новую версию документа
        var newVersion = new ClinicalDocument
        {
            Id = Guid.NewGuid(),
            EncounterId = currentVersion.EncounterId,
            StaffId = currentVersion.StaffId,
            Title = dto.Title ?? currentVersion.Title,
            TemplateId = currentVersion.TemplateId,
            DocumentType = currentVersion.DocumentType,
            ExaminationDate = dto.ExaminationDate ?? currentVersion.ExaminationDate,
            StructuredData = dto.StructuredData ?? currentVersion.StructuredData,
            // TextContent обновляется явно, если передан в dto (даже если это пустая строка)
            TextContent = dto.TextContent != null ? dto.TextContent : currentVersion.TextContent,
            PreviousVersionId = currentVersion.Id,
            VersionNumber = currentVersion.VersionNumber + 1,
            IsCurrentVersion = true,
            CreatedByStaffId = currentVersion.CreatedByStaffId,
            CreatedAt = currentVersion.CreatedAt,
            ModifiedByStaffId = currentUserId,
            ModifiedAt = DateTime.UtcNow,
            IsSigned = false,
            
            // Копируем ключевые поля (или извлекаем из нового JSON)
            PrimaryDiagnosisICD10 = currentVersion.PrimaryDiagnosisICD10,
            PrimaryDiagnosisDescription = currentVersion.PrimaryDiagnosisDescription,
            BloodPressureSystolic = currentVersion.BloodPressureSystolic,
            BloodPressureDiastolic = currentVersion.BloodPressureDiastolic,
            HeartRate = currentVersion.HeartRate,
            Temperature = currentVersion.Temperature,
            RespiratoryRate = currentVersion.RespiratoryRate,
            SpO2 = currentVersion.SpO2
        };

        // Если изменился StructuredData, извлекаем ключевые поля заново И перегенерируем textContent из шаблона
        if (dto.StructuredData != null)
        {
            try
            {
                var structuredDataElement = JsonSerializer.Deserialize<JsonElement>(dto.StructuredData);
                ExtractKeyFieldsFromJson(structuredDataElement, newVersion);
                
                // Если документ создан из шаблона, перегенерируем textContent из шаблона
                if (currentVersion.DocTemplateId.HasValue && !string.IsNullOrEmpty(dto.StructuredData))
                {
                    var template = await _context.DocTemplates
                        .FirstOrDefaultAsync(t => t.Id == currentVersion.DocTemplateId.Value && !t.IsDeleted && t.IsActive, cancellationToken);
                    
                    if (template != null && !string.IsNullOrEmpty(template.PrintTemplate))
                    {
                        // Перегенерируем textContent из шаблона с новыми данными
                        var regeneratedTextContent = GenerateTextFromTemplate(template.PrintTemplate, structuredDataElement);
                        if (!string.IsNullOrEmpty(regeneratedTextContent))
                        {
                            newVersion.TextContent = regeneratedTextContent;
                        }
                    }
                }
            }
            catch (JsonException ex)
            {
                throw new InvalidOperationException($"Invalid JSON in StructuredData: {ex.Message}", ex);
            }
        }

        // Помечаем старую версию как неактивную
        currentVersion.IsCurrentVersion = false;

        await _context.ClinicalDocuments.AddAsync(newVersion, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("ClinicalDocument {DocumentId} updated (new version {VersionNumber}) by User {UserId}",
            currentVersion.Id, newVersion.VersionNumber, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Update",
            entityType: nameof(ClinicalDocument),
            entityId: currentVersion.Id.ToString(),
            description: $"Document updated. New version: {newVersion.Id}",
            cancellationToken: cancellationToken);

        // Получаем новую версию
        var updatedDocument = await _context.ClinicalDocuments
            .Include(d => d.Staff)
            .Include(d => d.SignedByStaff)
            .Include(d => d.Encounter)
                .ThenInclude(e => e.Patient)
            .FirstOrDefaultAsync(d => d.Id == newVersion.Id, cancellationToken);

        return _mapper.Map<ClinicalDocumentDto>(updatedDocument!);
    }

    public async Task<ClinicalDocumentDto> SignAsync(SignClinicalDocumentDto dto, CancellationToken cancellationToken = default)
    {
        var document = await _context.ClinicalDocuments
            .Include(d => d.Encounter)
            .FirstOrDefaultAsync(d => d.Id == dto.DocumentId && !d.IsDeleted && d.IsCurrentVersion, cancellationToken);

        if (document == null)
            throw new KeyNotFoundException($"ClinicalDocument with ID {dto.DocumentId} not found");

        if (document.IsSigned)
            throw new InvalidOperationException("Document is already signed.");

        // Проверяем существование врача
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.Id == dto.SignedByStaffId && !s.IsDeleted, cancellationToken);

        if (staff == null)
            throw new InvalidOperationException($"Staff with ID {dto.SignedByStaffId} not found");

        // ⭐ БИЗНЕС-ЛОГИКА: Проверка клинических правил перед подписанием
        List<ClinicalRuleWarningDto>? warnings = null;
        if (_clinicalRulesService != null)
        {
            warnings = await _clinicalRulesService.ValidateDocumentAsync(document, cancellationToken);
            if (warnings != null && warnings.Any())
            {
                _logger.LogWarning(
                    "Clinical rules validation found {Count} warnings for Document {DocumentId} before signing",
                    warnings.Count, document.Id);
            }
        }

        // Генерируем цифровую подпись (хэш документа)
        var documentContent = $"{document.Id}|{document.StructuredData}|{document.TextContent ?? ""}|{dto.SignedByStaffId}|{DateTime.UtcNow:O}";
        var documentHash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(documentContent));
        var documentHashString = Convert.ToBase64String(documentHash);

        document.IsSigned = true;
        document.SignedAt = DateTime.UtcNow;
        document.SignedByStaffId = dto.SignedByStaffId;
        document.DigitalSignature = dto.DigitalSignature ?? documentHashString;
        document.UpdatedAt = DateTime.UtcNow;

        // ⭐ БИЗНЕС-ЛОГИКА: Автоматическое создание записи в истории болезни
        // Загружаем Encounter с Patient для получения PatientId
        var encounter = await _context.Encounters
            .Include(e => e.Patient)
            .FirstOrDefaultAsync(e => e.Id == document.EncounterId && !e.IsDeleted, cancellationToken);

        if (encounter != null)
        {
            // Извлекаем витальные показатели из StructuredData для MedicalHistoryEntry
            var vitalSignsJson = ExtractVitalSignsJson(document);

            // Создаем запись в истории болезни
            var medicalHistoryEntry = new MedicalHistoryEntry
            {
                PatientId = encounter.PatientId,
                EntryType = "progress_note",
                Title = $"Клинический документ: {document.Title}",
                Description = $"Подписан документ типа {document.DocumentType}. " +
                              (!string.IsNullOrEmpty(document.PrimaryDiagnosisDescription)
                                  ? $"Диагноз: {document.PrimaryDiagnosisICD10} - {document.PrimaryDiagnosisDescription}"
                                  : ""),
                EntryDate = document.ExaminationDate,
                RelatedDocumentId = document.Id,
                RelatedAppointmentId = encounter.AppointmentId,
                CreatedByStaffId = dto.SignedByStaffId,
                Category = "ClinicalDocument",
                VitalSignsJson = vitalSignsJson,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.MedicalHistoryEntries.Add(medicalHistoryEntry);

            _logger.LogInformation(
                "Created MedicalHistoryEntry {EntryId} for signed ClinicalDocument {DocumentId} (Patient {PatientId})",
                medicalHistoryEntry.Id, document.Id, encounter.PatientId);
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("ClinicalDocument {DocumentId} signed by Staff {StaffId}",
            document.Id, dto.SignedByStaffId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: dto.SignedByStaffId.ToString(),
            action: "Sign",
            entityType: nameof(ClinicalDocument),
            entityId: document.Id.ToString(),
            description: $"Document signed. DigitalSignature: {document.DigitalSignature}",
            cancellationToken: cancellationToken);

        // ⭐ БИЗНЕС-ЛОГИКА: Умное завершение Encounter при подписании финального документа
        if (encounter != null && IsFinalDocument(document.DocumentType) && encounter.Status == EncounterStatus.InProgress)
        {
            try
            {
                if (_encounterService != null)
                {
                    // Используем EncounterService для завершения (вызовет все триггеры: закрытие Appointment, события и т.д.)
                    await _encounterService.CompleteAsync(
                        encounter.Id,
                        encounter.EndTime ?? DateTime.UtcNow,
                        dto.SignedByStaffId,
                        cancellationToken);

                    _logger.LogInformation(
                        "Auto-completed Encounter {EncounterId} due to signing of final document {DocumentId} (Type: {DocumentType})",
                        encounter.Id, document.Id, document.DocumentType);

                    // Аудит автоматического завершения
                    await _auditService.LogActionAsync(
                        userId: dto.SignedByStaffId.ToString(),
                        action: "AutoComplete",
                        entityType: nameof(Encounter),
                        entityId: encounter.Id.ToString(),
                        description: $"Encounter automatically completed due to signing of final document {document.Id} (Type: {document.DocumentType})",
                        cancellationToken: cancellationToken);
                }
                else
                {
                    // Fallback: если EncounterService не доступен, завершаем напрямую
                    encounter.Status = EncounterStatus.Completed;
                    encounter.EndTime = encounter.EndTime ?? DateTime.UtcNow;
                    encounter.UpdatedAt = DateTime.UtcNow;

                    // Закрываем связанный Appointment
                    if (encounter.AppointmentId.HasValue)
                    {
                        var appointment = await _context.Appointments
                            .FirstOrDefaultAsync(a => a.Id == encounter.AppointmentId.Value && !a.IsDeleted, cancellationToken);

                        if (appointment != null && appointment.Status != AppointmentStatus.Completed)
                        {
                            appointment.Status = AppointmentStatus.Completed;
                            appointment.ActualEndTime = encounter.EndTime;
                            appointment.UpdatedAt = DateTime.UtcNow;
                        }
                    }

                    await _context.SaveChangesAsync(cancellationToken);

                    _logger.LogInformation(
                        "Auto-completed Encounter {EncounterId} (fallback mode) due to signing of final document {DocumentId}",
                        encounter.Id, document.Id);
                }
            }
            catch (Exception ex)
            {
                // Логируем ошибку, но не прерываем процесс подписания документа
                _logger.LogWarning(
                    ex,
                    "Failed to auto-complete Encounter {EncounterId} after signing document {DocumentId}. Document is still signed.",
                    encounter.Id, document.Id);
            }
        }

        // ⭐ БИЗНЕС-ЛОГИКА: Публикация события через CAP (Outbox Pattern)
        if (_capPublisher != null && encounter != null)
        {
            var documentSignedEvent = new ClinicalDocumentSignedEvent
            {
                DocumentId = document.Id,
                EncounterId = document.EncounterId,
                PatientId = encounter.PatientId,
                StaffId = document.StaffId,
                StaffName = $"{staff.LastName} {staff.FirstName} {staff.MiddleName ?? ""}".Trim(),
                DocumentTitle = document.Title,
                DocumentType = document.DocumentType,
                ExaminationDate = document.ExaminationDate,
                SignedAt = document.SignedAt!.Value,
                SignedByStaffId = dto.SignedByStaffId,
                PrimaryDiagnosisICD10 = document.PrimaryDiagnosisICD10,
                PrimaryDiagnosisDescription = document.PrimaryDiagnosisDescription,
                BloodPressureSystolic = document.BloodPressureSystolic,
                BloodPressureDiastolic = document.BloodPressureDiastolic,
                HeartRate = document.HeartRate,
                Temperature = document.Temperature,
                RespiratoryRate = document.RespiratoryRate,
                SpO2 = document.SpO2
            };

            await _capPublisher.PublishAsync("clinical.document.signed", documentSignedEvent, cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Published clinical.document.signed event for DocumentId: {DocumentId} via CAP Outbox",
                document.Id);
        }

        // Получаем подписанный документ
        var signedDocument = await _context.ClinicalDocuments
            .Include(d => d.Staff)
            .Include(d => d.SignedByStaff)
            .Include(d => d.Encounter)
                .ThenInclude(e => e.Patient)
            .FirstOrDefaultAsync(d => d.Id == document.Id, cancellationToken);

        var result = _mapper.Map<ClinicalDocumentDto>(signedDocument!);
        
        // Добавляем предупреждения от системы контроля качества
        if (warnings != null && warnings.Any())
        {
            result.Warnings = warnings;
        }

        return result;
    }

    public async Task<IEnumerable<ClinicalDocumentDto>> SearchAsync(string searchText, Guid? patientId = null, CancellationToken cancellationToken = default)
    {
        var query = _context.ClinicalDocuments
            .Include(d => d.Staff)
            .Include(d => d.Encounter)
                .ThenInclude(e => e.Patient)
            .AsNoTracking()
            .Where(d => !d.IsDeleted && d.IsCurrentVersion);

        if (patientId.HasValue)
        {
            query = query.Where(d => d.Encounter.PatientId == patientId.Value);
        }

        // Полнотекстовый поиск по TextContent (PostgreSQL tsvector)
        query = query.Where(d => 
            d.TextContent != null && 
            EF.Functions.ToTsVector("russian", d.TextContent).Matches(EF.Functions.ToTsQuery("russian", searchText)));

        var documents = await query
            .OrderByDescending(d => d.ExaminationDate)
            .Take(100) // Ограничиваем результаты
            .ToListAsync(cancellationToken);

        return _mapper.Map<IEnumerable<ClinicalDocumentDto>>(documents);
    }

    public async Task<IEnumerable<ClinicalDocumentDto>> GetAllAsync(
        Guid? patientId = null,
        Guid? staffId = null,
        ClinicalDocumentType? documentType = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        bool? isSigned = null,
        string? searchText = null,
        CancellationToken cancellationToken = default)
    {
        // Используем проекцию вместо Include для избежания циклических ссылок
        var query = _context.ClinicalDocuments
            .AsNoTracking()
            .Where(d => !d.IsDeleted && d.IsCurrentVersion);

        // Фильтры (используем EncounterId для фильтрации по PatientId)
        if (patientId.HasValue)
        {
            // Получаем EncounterId для данного PatientId
            var patientEncounterIds = await _context.Encounters
                .AsNoTracking()
                .Where(e => e.PatientId == patientId.Value && !e.IsDeleted)
                .Select(e => e.Id)
                .ToListAsync(cancellationToken);
            
            query = query.Where(d => patientEncounterIds.Contains(d.EncounterId));
        }

        if (staffId.HasValue)
        {
            query = query.Where(d => d.StaffId == staffId.Value);
        }

        if (documentType.HasValue)
        {
            query = query.Where(d => d.DocumentType == documentType.Value);
        }

        if (dateFrom.HasValue)
        {
            query = query.Where(d => d.ExaminationDate >= dateFrom.Value);
        }

        if (dateTo.HasValue)
        {
            query = query.Where(d => d.ExaminationDate <= dateTo.Value);
        }

        if (isSigned.HasValue)
        {
            query = query.Where(d => d.IsSigned == isSigned.Value);
        }

        // Поиск по тексту (в названии, текстовом содержимом или диагнозе)
        if (!string.IsNullOrWhiteSpace(searchText))
        {
            var searchLower = searchText.ToLower();
            // Получаем PatientIds для поиска по имени пациента
            var patientIds = await _context.Patients
                .AsNoTracking()
                .Where(p => !p.IsDeleted && (
                    (p.LastName != null && p.LastName.ToLower().Contains(searchLower)) ||
                    (p.FirstName != null && p.FirstName.ToLower().Contains(searchLower)) ||
                    (p.MiddleName != null && p.MiddleName.ToLower().Contains(searchLower))
                ))
                .Select(p => p.Id)
                .ToListAsync(cancellationToken);
            
            var encounterIdsForSearch = patientIds.Any() 
                ? await _context.Encounters
                    .AsNoTracking()
                    .Where(e => patientIds.Contains(e.PatientId) && !e.IsDeleted)
                    .Select(e => e.Id)
                    .ToListAsync(cancellationToken)
                : new List<Guid>();
            
            query = query.Where(d =>
                (d.Title != null && d.Title.ToLower().Contains(searchLower)) ||
                (d.TextContent != null && d.TextContent.ToLower().Contains(searchLower)) ||
                (d.PrimaryDiagnosisDescription != null && d.PrimaryDiagnosisDescription.ToLower().Contains(searchLower)) ||
                encounterIdsForSearch.Contains(d.EncounterId)
            );
        }

        // Загружаем Staff и Encounter отдельно для избежания циклических ссылок
        var staffIds = await query
            .Where(d => d.StaffId != Guid.Empty)
            .Select(d => d.StaffId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var signedByStaffIds = await query
            .Where(d => d.SignedByStaffId.HasValue)
            .Select(d => d.SignedByStaffId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        var encounterIds = await query
            .Select(d => d.EncounterId)
            .Distinct()
            .ToListAsync(cancellationToken);

        var staffDict = staffIds.Any() || signedByStaffIds.Any()
            ? await _context.Staff
                .AsNoTracking()
                .Where(s => (staffIds.Contains(s.Id) || signedByStaffIds.Contains(s.Id)) && !s.IsDeleted)
                .Select(s => new
                {
                    s.Id,
                    Name = $"{s.LastName} {s.FirstName} {s.MiddleName}".Trim()
                })
                .ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken)
            : new Dictionary<Guid, string>();

        var encountersDict = encounterIds.Any()
            ? await _context.Encounters
                .AsNoTracking()
                .Include(e => e.Patient)
                .Where(e => encounterIds.Contains(e.Id) && !e.IsDeleted)
                .Select(e => new
                {
                    e.Id,
                    PatientId = e.PatientId,
                    PatientName = e.Patient != null 
                        ? $"{e.Patient.LastName} {e.Patient.FirstName} {e.Patient.MiddleName}".Trim() 
                        : null
                })
                .ToDictionaryAsync(e => e.Id, e => (e.PatientId, e.PatientName), cancellationToken)
            : new Dictionary<Guid, (Guid PatientId, string? PatientName)>();

        // Используем проекцию для безопасного маппинга без циклических ссылок
        var documents = await query
            .OrderByDescending(d => d.ExaminationDate)
            .Select(d => new
            {
                d.Id,
                d.EncounterId,
                StaffId = d.StaffId,
                SignedByStaffId = d.SignedByStaffId,
                d.Title,
                d.DocumentType,
                d.PrimaryDiagnosisICD10,
                d.PrimaryDiagnosisDescription,
                d.BloodPressureSystolic,
                d.BloodPressureDiastolic,
                d.HeartRate,
                d.Temperature,
                d.RespiratoryRate,
                d.SpO2,
                d.ExaminationDate,
                d.TextContent,
                d.StructuredData,
                d.IsSigned,
                d.SignedAt,
                d.VersionNumber,
                d.IsCurrentVersion
            })
            .ToListAsync(cancellationToken);

        // Маппим в DTO вручную для избежания циклических ссылок
        return documents.Select(d => new ClinicalDocumentDto
        {
            Id = d.Id,
            EncounterId = d.EncounterId,
            StaffId = d.StaffId,
            StaffName = staffDict.TryGetValue(d.StaffId, out var staffName) ? staffName : string.Empty,
            SignedByStaffId = d.SignedByStaffId,
            Title = d.Title ?? string.Empty,
            DocumentType = d.DocumentType,
            PrimaryDiagnosisICD10 = d.PrimaryDiagnosisICD10,
            PrimaryDiagnosisDescription = d.PrimaryDiagnosisDescription,
            BloodPressureSystolic = d.BloodPressureSystolic,
            BloodPressureDiastolic = d.BloodPressureDiastolic,
            HeartRate = d.HeartRate,
            Temperature = d.Temperature,
            RespiratoryRate = d.RespiratoryRate,
            SpO2 = d.SpO2,
            ExaminationDate = d.ExaminationDate,
            TextContent = d.TextContent,
            StructuredData = d.StructuredData ?? "{}",
            IsSigned = d.IsSigned,
            SignedAt = d.SignedAt,
            VersionNumber = d.VersionNumber,
            IsCurrentVersion = d.IsCurrentVersion,
            PatientId = encountersDict.TryGetValue(d.EncounterId, out var enc) ? enc.PatientId : null,
            PatientName = encountersDict.TryGetValue(d.EncounterId, out var encounter) ? encounter.PatientName ?? string.Empty : string.Empty
        });
    }

    /// <summary>
    /// Извлечение ключевых полей из JSONB структурированных данных
    /// </summary>
    private void ExtractKeyFieldsFromJson(JsonElement jsonElement, ClinicalDocument document)
    {
        // Извлекаем основной диагноз
        if (jsonElement.TryGetProperty("assessment", out var assessment) &&
            assessment.TryGetProperty("diagnoses", out var diagnoses) &&
            diagnoses.ValueKind == JsonValueKind.Array)
        {
            foreach (var diagnosis in diagnoses.EnumerateArray())
            {
                if (diagnosis.TryGetProperty("type", out var type) &&
                    type.GetString() == "main")
                {
                    if (diagnosis.TryGetProperty("icd10", out var icd10))
                        document.PrimaryDiagnosisICD10 = icd10.GetString();

                    if (diagnosis.TryGetProperty("description", out var description))
                        document.PrimaryDiagnosisDescription = description.GetString();

                    break; // Только первый основной диагноз
                }
            }
        }

        // Извлекаем витальные показатели
        if (jsonElement.TryGetProperty("objective", out var objective) &&
            objective.TryGetProperty("vital_signs", out var vitalSigns))
        {
            if (vitalSigns.TryGetProperty("bp_sys", out var bpSys) && bpSys.ValueKind == JsonValueKind.Number)
                document.BloodPressureSystolic = bpSys.GetInt32();

            if (vitalSigns.TryGetProperty("bp_dia", out var bpDia) && bpDia.ValueKind == JsonValueKind.Number)
                document.BloodPressureDiastolic = bpDia.GetInt32();

            if (vitalSigns.TryGetProperty("heart_rate", out var heartRate) && heartRate.ValueKind == JsonValueKind.Number)
                document.HeartRate = heartRate.GetInt32();

            if (vitalSigns.TryGetProperty("temperature", out var temp) && temp.ValueKind == JsonValueKind.Number)
                document.Temperature = temp.GetDecimal();

            if (vitalSigns.TryGetProperty("respiratory_rate", out var respRate) && respRate.ValueKind == JsonValueKind.Number)
                document.RespiratoryRate = respRate.GetInt32();

            if (vitalSigns.TryGetProperty("spo2", out var spo2) && spo2.ValueKind == JsonValueKind.Number)
                document.SpO2 = spo2.GetInt32();
        }
    }

    /// <summary>
    /// Извлечение витальных показателей из документа для MedicalHistoryEntry
    /// </summary>
    private string? ExtractVitalSignsJson(ClinicalDocument document)
    {
        var vitalSigns = new Dictionary<string, object?>();

        if (document.BloodPressureSystolic.HasValue && document.BloodPressureDiastolic.HasValue)
        {
            vitalSigns["bloodPressure"] = $"{document.BloodPressureSystolic}/{document.BloodPressureDiastolic}";
            vitalSigns["bloodPressureSystolic"] = document.BloodPressureSystolic.Value;
            vitalSigns["bloodPressureDiastolic"] = document.BloodPressureDiastolic.Value;
        }

        if (document.HeartRate.HasValue)
            vitalSigns["heartRate"] = document.HeartRate.Value;

        if (document.Temperature.HasValue)
            vitalSigns["temperature"] = document.Temperature.Value;

        if (document.RespiratoryRate.HasValue)
            vitalSigns["respiratoryRate"] = document.RespiratoryRate.Value;

        if (document.SpO2.HasValue)
            vitalSigns["spo2"] = document.SpO2.Value;

        if (vitalSigns.Count == 0)
            return null;

        return JsonSerializer.Serialize(vitalSigns);
    }

    /// <summary>
    /// Проверка, является ли документ финальным (завершающим прием)
    /// </summary>
    private bool IsFinalDocument(ClinicalDocumentType documentType)
    {
        return documentType switch
        {
            ClinicalDocumentType.DischargeSummary => true,      // Выписной эпикриз
            ClinicalDocumentType.ConsultationNote => true,      // Консультативное заключение
            ClinicalDocumentType.ProcedureNote => true,         // Протокол процедуры
            _ => false
        };
    }

    /// <summary>
    /// Создать документ из шаблона умного осмотра (Smart Assessment)
    /// </summary>
    public async Task<ClinicalDocumentDto> CreateFromTemplateAsync(
        Guid templateId,
        Guid encounterId,
        string structuredDataJson,
        List<Guid>? attachmentIds,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        // 1. Загружаем шаблон
        var template = await _context.DocTemplates
            .FirstOrDefaultAsync(t => t.Id == templateId && !t.IsDeleted && t.IsActive, cancellationToken);

        if (template == null)
            throw new InvalidOperationException($"Template with ID {templateId} not found or inactive");

        // 2. Валидация: проверяем существование Encounter
        var encounter = await _context.Encounters
            .Include(e => e.Patient)
            .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new InvalidOperationException($"Encounter with ID {encounterId} not found");

        // 3. Получаем StaffId из currentUserId
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.UserId == currentUserId && !s.IsDeleted, cancellationToken);

        if (staff == null)
            throw new InvalidOperationException($"Staff not found for user {currentUserId}");

        // 4. Валидация: нельзя создавать документ для подписанного Encounter
        if (encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot create document for signed Encounter.");

        // 5. Парсим JSON данные
        JsonElement structuredDataElement;
        try
        {
            structuredDataElement = JsonSerializer.Deserialize<JsonElement>(structuredDataJson);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException($"Invalid JSON in StructuredData: {ex.Message}", ex);
        }

        // 6. Генерируем HTML текст из шаблона
        var textContent = GenerateTextFromTemplate(template.PrintTemplate, structuredDataElement);
        
        // Если textContent пустой или содержит только пустые плейсхолдеры после обработки,
        // используем базовую структуру шаблона (без замены плейсхолдеров)
        // Это гарантирует, что врач увидит структуру документа для заполнения
        if (string.IsNullOrWhiteSpace(textContent) || 
            (textContent.Trim().Length < 100 && !textContent.Contains("<h") && !textContent.Contains("<div")))
        {
            // Если шаблон существует, используем его как есть (даже с плейсхолдерами)
            // Врач увидит структуру и сможет заполнить через WYSIWYG редактор
            if (!string.IsNullOrEmpty(template.PrintTemplate))
            {
                textContent = template.PrintTemplate;
            }
            else if (!string.IsNullOrEmpty(template.Title))
            {
                textContent = $"<h2>{template.Title}</h2><p>Документ создан из шаблона. Заполните данные через редактор.</p>";
            }
            else
            {
                textContent = "<p>Документ создан из шаблона. Заполните данные через редактор.</p>";
            }
        }

        // 7. Создаем документ
        var document = new ClinicalDocument
        {
            EncounterId = encounterId,
            StaffId = staff.Id,
            Title = template.Title,
            DocTemplateId = templateId,
            TemplateType = template.VisitStage.ToString(),
            DocumentType = ClinicalDocumentType.SOAPNote, // По умолчанию для умных осмотров
            ExaminationDate = DateTime.UtcNow,
            StructuredData = structuredDataJson,
            TextContent = textContent,
            CreatedByStaffId = currentUserId,
            CreatedAt = DateTime.UtcNow,
            VersionNumber = 1,
            IsCurrentVersion = true,
            IsSigned = false
        };

        // 8. Извлекаем ключевые поля из JSON
        ExtractKeyFieldsFromJson(structuredDataElement, document);

        // 9. Сохраняем документ
        await _context.ClinicalDocuments.AddAsync(document, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        // 10. Привязываем файлы (если указаны)
        if (attachmentIds != null && attachmentIds.Any())
        {
            var attachments = await _context.DocumentAttachments
                .Where(a => attachmentIds.Contains(a.Id) && !a.IsDeleted && a.ClinicalDocumentId == Guid.Empty)
                .ToListAsync(cancellationToken);

            foreach (var attachment in attachments)
            {
                attachment.ClinicalDocumentId = document.Id;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation(
            "ClinicalDocument {DocumentId} created from template {TemplateId} for Encounter {EncounterId} by User {UserId}",
            document.Id, templateId, encounterId, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "CreateFromTemplate",
            entityType: nameof(ClinicalDocument),
            entityId: document.Id.ToString(),
            description: $"Created document {document.Title} from template {template.Code} for encounter {encounter.Id}",
            cancellationToken: cancellationToken);

        // Получаем созданный документ с навигационными свойствами
        // ВАЖНО: Включаем Encounter.Patient для правильного маппинга PatientId в DTO
        var createdDocument = await _context.ClinicalDocuments
            .Include(d => d.Staff)
            .Include(d => d.Encounter)
                .ThenInclude(e => e.Patient)
            .Include(d => d.DocTemplate)
            .Include(d => d.Attachments)
            .FirstOrDefaultAsync(d => d.Id == document.Id, cancellationToken);

        return _mapper.Map<ClinicalDocumentDto>(createdDocument);
    }

    /// <summary>
    /// Генерирует HTML текст из шаблона с заменой плейсхолдеров
    /// Поддерживает простые плейсхолдеры {{field}} и условные блоки {{#field}}...{{/field}}
    /// </summary>
    private string GenerateTextFromTemplate(string template, JsonElement data)
    {
        if (string.IsNullOrEmpty(template))
            return string.Empty;

        var result = template;

        // Обрабатываем условные блоки {{#field}}...{{/field}} для булевых значений
        result = ProcessConditionalBlocks(result, data);

        // Заменяем простые плейсхолдеры {{path}}
        result = ReplacePlaceholders(result, data);

        return result;
    }

    /// <summary>
    /// Обрабатывает условные блоки {{#field}}...{{/field}}
    /// </summary>
    private string ProcessConditionalBlocks(string template, JsonElement data)
    {
        // Паттерн для поиска условных блоков: {{#field}}...{{/field}}
        var pattern = @"\{\{#(\w+(?:\.\w+)*)\}\}(.*?)\{\{/\1\}\}";
        var regex = new Regex(pattern, RegexOptions.Singleline | RegexOptions.IgnoreCase);

        return regex.Replace(template, match =>
        {
            var fieldPath = match.Groups[1].Value;
            var content = match.Groups[2].Value;

            // Получаем значение по пути
            var value = GetValueByPath(data, fieldPath);

            // Если значение истинно (true, не null, не пустая строка), возвращаем содержимое
            if (IsTruthy(value))
            {
                // Рекурсивно обрабатываем вложенные плейсхолдеры
                return ReplacePlaceholders(content, data);
            }

            return string.Empty;
        });
    }

    /// <summary>
    /// Заменяет плейсхолдеры {{path}} на значения из JSON
    /// </summary>
    private string ReplacePlaceholders(string template, JsonElement data)
    {
        // Паттерн для поиска плейсхолдеров: {{path}}
        var pattern = @"\{\{(\w+(?:\.\w+)*)\}\}";
        var regex = new Regex(pattern, RegexOptions.IgnoreCase);

        return regex.Replace(template, match =>
        {
            var fieldPath = match.Groups[1].Value;
            var value = GetValueByPath(data, fieldPath);
            return FormatValue(value);
        });
    }

    /// <summary>
    /// Получает значение из JSON по пути (например, "vitalSigns.bloodPressureSystolic")
    /// </summary>
    private JsonElement? GetValueByPath(JsonElement element, string path)
    {
        var parts = path.Split('.');
        var current = element;

        foreach (var part in parts)
        {
            if (current.ValueKind == JsonValueKind.Object && current.TryGetProperty(part, out var property))
            {
                current = property;
            }
            else
            {
                return null;
            }
        }

        return current;
    }

    /// <summary>
    /// Проверяет, является ли значение "истинным" (для условных блоков)
    /// </summary>
    private bool IsTruthy(JsonElement? element)
    {
        if (!element.HasValue)
            return false;

        var value = element.Value;

        switch (value.ValueKind)
        {
            case JsonValueKind.True:
                return true;
            case JsonValueKind.False:
                return false;
            case JsonValueKind.Null:
                return false;
            case JsonValueKind.String:
                return !string.IsNullOrWhiteSpace(value.GetString());
            case JsonValueKind.Number:
                return value.GetDecimal() != 0;
            case JsonValueKind.Array:
                return value.GetArrayLength() > 0;
            case JsonValueKind.Object:
                return value.EnumerateObject().Any();
            default:
                return false;
        }
    }

    /// <summary>
    /// Форматирует значение для вставки в шаблон
    /// </summary>
    private string FormatValue(JsonElement? element)
    {
        if (!element.HasValue)
            return string.Empty;

        var value = element.Value;

        switch (value.ValueKind)
        {
            case JsonValueKind.String:
                return value.GetString() ?? string.Empty;
            case JsonValueKind.Number:
                // Для целых чисел возвращаем без десятичных знаков
                if (value.TryGetInt32(out var intValue))
                    return intValue.ToString();
                // Для дробных чисел возвращаем с 2 знаками после запятой
                return value.GetDecimal().ToString("F2");
            case JsonValueKind.True:
                return "Да";
            case JsonValueKind.False:
                return "Нет";
            case JsonValueKind.Null:
                return string.Empty;
            case JsonValueKind.Array:
                return string.Join(", ", value.EnumerateArray().Select(v => FormatValue(v)));
            case JsonValueKind.Object:
                return JsonSerializer.Serialize(value);
            default:
                return string.Empty;
        }
    }

    /// <summary>
    /// Получить последние значения из предыдущего осмотра пациента
    /// Используется для копирования данных в новый документ
    /// </summary>
    public async Task<LastDocumentValuesDto?> GetLastValuesAsync(Guid patientId, Guid? excludeDocumentId = null, CancellationToken cancellationToken = default)
    {
        // Получаем EncounterId для пациента
        var encounterIds = await _context.Encounters
            .AsNoTracking()
            .Where(e => e.PatientId == patientId && !e.IsDeleted)
            .Select(e => e.Id)
            .ToListAsync(cancellationToken);

        if (!encounterIds.Any())
            return null;

        // Находим последний подписанный документ для этого пациента
        var query = _context.ClinicalDocuments
            .AsNoTracking()
            .Where(d => encounterIds.Contains(d.EncounterId)
                && !d.IsDeleted
                && d.IsCurrentVersion
                && d.IsSigned);

        if (excludeDocumentId.HasValue)
        {
            query = query.Where(d => d.Id != excludeDocumentId.Value);
        }

        var lastDocument = await query
            .OrderByDescending(d => d.ExaminationDate)
            .ThenByDescending(d => d.SignedAt)
            .FirstOrDefaultAsync(cancellationToken);

        if (lastDocument == null)
            return null;

        var result = new LastDocumentValuesDto
        {
            LastDocumentId = lastDocument.Id,
            LastExaminationDate = lastDocument.ExaminationDate,
            StructuredData = lastDocument.StructuredData,
            TextContent = lastDocument.TextContent,
            PrimaryDiagnosisICD10 = lastDocument.PrimaryDiagnosisICD10,
            PrimaryDiagnosisDescription = lastDocument.PrimaryDiagnosisDescription,
            Vitals = new LastVitalsDto
            {
                BloodPressureSystolic = lastDocument.BloodPressureSystolic,
                BloodPressureDiastolic = lastDocument.BloodPressureDiastolic,
                HeartRate = lastDocument.HeartRate,
                Temperature = lastDocument.Temperature,
                RespiratoryRate = lastDocument.RespiratoryRate,
                SpO2 = lastDocument.SpO2
            }
        };

        _logger.LogInformation("Retrieved last document values for Patient {PatientId} from Document {DocumentId}",
            patientId, lastDocument.Id);

        return result;
    }

    /// <summary>
    /// Автоматическое подтягивание свежих анализов в документ (Data Pull)
    /// Ищет новые результаты ClinicalObservation (Lab) за последние 24 часа и добавляет их в Objective секцию
    /// </summary>
    private async Task PullRecentLabResultsIntoDocumentAsync(ClinicalDocument document, Guid patientId, CancellationToken cancellationToken)
    {
        try
        {
            // Ищем новые результаты анализов за последние 24 часа
            var last24Hours = DateTime.UtcNow.AddHours(-24);
            var recentLabResults = await _context.ClinicalObservations
                .AsNoTracking()
                .Include(o => o.Encounter)
                .Where(o => !o.IsDeleted
                    && o.Encounter.PatientId == patientId
                    && o.Category == "Lab"
                    && o.EffectiveDateTime >= last24Hours
                    && o.Status == "final") // Только финальные результаты
                .OrderByDescending(o => o.EffectiveDateTime)
                .Take(20) // Ограничиваем количество
                .ToListAsync(cancellationToken);

            if (!recentLabResults.Any())
            {
                _logger.LogDebug("No recent lab results found for Patient {PatientId} in last 24 hours", patientId);
                return;
            }

            // Парсим StructuredData документа
            JsonElement structuredDataElement;
            try
            {
                structuredDataElement = JsonSerializer.Deserialize<JsonElement>(document.StructuredData ?? "{}");
            }
            catch
            {
                structuredDataElement = JsonSerializer.Deserialize<JsonElement>("{}");
            }

            // Получаем или создаем секцию Objective
            var structuredDataDict = new Dictionary<string, object>();
            if (structuredDataElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var prop in structuredDataElement.EnumerateObject())
                {
                    structuredDataDict[prop.Name] = JsonSerializer.Deserialize<object>(prop.Value.GetRawText()) ?? new object();
                }
            }

            // Получаем или создаем секцию Objective
            Dictionary<string, object> objectiveDict;
            if (structuredDataDict.ContainsKey("objective") && structuredDataDict["objective"] is JsonElement objElement)
            {
                objectiveDict = JsonSerializer.Deserialize<Dictionary<string, object>>(objElement.GetRawText()) ?? new Dictionary<string, object>();
            }
            else
            {
                objectiveDict = new Dictionary<string, object>();
            }

            // Формируем текст с результатами анализов
            var labResultsText = new StringBuilder();
            labResultsText.AppendLine($"Лаборатория ({DateTime.UtcNow:dd.MM.yyyy}):");

            foreach (var labResult in recentLabResults)
            {
                try
                {
                    var valueJson = JsonSerializer.Deserialize<JsonElement>(labResult.Value);
                    var testName = labResult.DisplayName ?? labResult.Code;
                    var value = "N/A";
                    var unit = "";

                    if (valueJson.TryGetProperty("value", out var valueProp))
                    {
                        value = valueProp.GetRawText();
                    }

                    if (valueJson.TryGetProperty("unit", out var unitProp))
                    {
                        unit = unitProp.GetString() ?? "";
                    }

                    var interpretation = labResult.Interpretation;
                    var interpretationText = interpretation switch
                    {
                        "high" => "↑",
                        "low" => "↓",
                        "critical" => "⚠",
                        _ => ""
                    };

                    labResultsText.AppendLine($"  • {testName}: {value} {unit} {interpretationText}");
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to parse lab result {ObservationId} for document {DocumentId}",
                        labResult.Id, document.Id);
                }
            }

            // Добавляем результаты анализов в Objective секцию
            if (!objectiveDict.ContainsKey("labResults"))
            {
                objectiveDict["labResults"] = labResultsText.ToString().Trim();
            }
            else
            {
                // Если уже есть результаты, добавляем новые
                var existingLabResults = objectiveDict["labResults"]?.ToString() ?? "";
                objectiveDict["labResults"] = existingLabResults + "\n\n" + labResultsText.ToString().Trim();
            }

            // Обновляем StructuredData
            structuredDataDict["objective"] = objectiveDict;
            document.StructuredData = JsonSerializer.Serialize(structuredDataDict);

            _logger.LogInformation(
                "Pulled {Count} recent lab results into document {DocumentId} for Patient {PatientId}",
                recentLabResults.Count, document.Id, patientId);
        }
        catch (Exception ex)
        {
            // Логируем ошибку, но не прерываем создание документа
            _logger.LogWarning(ex, "Failed to pull recent lab results into document {DocumentId}", document.Id);
        }
    }
}

