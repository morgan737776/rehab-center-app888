using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с шаблонами документов
/// V4.0: Smart Templates - валидация и сохранение структурированных документов
/// </summary>
public class DocumentTemplateService : IDocumentTemplateService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<DocumentTemplateService> _logger;

    public DocumentTemplateService(
        RehabCenterDbContext context,
        ILogger<DocumentTemplateService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<bool> ValidateSoapNoteAsync(SoapNoteDto soapNote, CancellationToken cancellationToken = default)
    {
        try
        {
            // Базовая валидация структуры SOAP
            if (soapNote == null)
                return false;

            // Проверяем наличие хотя бы одной секции
            if (soapNote.Subjective == null && 
                soapNote.Objective == null && 
                soapNote.Assessment == null && 
                soapNote.Plan == null)
            {
                return false;
            }

            // Валидация Subjective
            if (soapNote.Subjective != null)
            {
                // Должны быть хотя бы жалобы или анамнез
                if (string.IsNullOrWhiteSpace(soapNote.Subjective.Complaints) &&
                    string.IsNullOrWhiteSpace(soapNote.Subjective.HistoryOfPresentIllness))
                {
                    // Это не критично, но предупреждаем
                    _logger.LogWarning("SOAP Subjective section is mostly empty");
                }
            }

            // Валидация Objective
            if (soapNote.Objective != null)
            {
                // Должны быть хотя бы витальные или физикальный осмотр
                if (soapNote.Objective.VitalSigns == null &&
                    soapNote.Objective.PhysicalExamination == null)
                {
                    _logger.LogWarning("SOAP Objective section is mostly empty");
                }
            }

            // Валидация Assessment
            if (soapNote.Assessment != null)
            {
                // Должен быть хотя бы основной диагноз или клиническое заключение
                if (soapNote.Assessment.PrimaryDiagnosis == null &&
                    string.IsNullOrWhiteSpace(soapNote.Assessment.ClinicalImpression))
                {
                    _logger.LogWarning("SOAP Assessment section is mostly empty");
                }
            }

            // Валидация Plan
            if (soapNote.Plan != null)
            {
                // Должен быть хотя бы план лечения или рекомендации
                if ((soapNote.Plan.Medications == null || !soapNote.Plan.Medications.Any()) &&
                    (soapNote.Plan.Procedures == null || !soapNote.Plan.Procedures.Any()) &&
                    (soapNote.Plan.Recommendations == null || !soapNote.Plan.Recommendations.Any()))
                {
                    _logger.LogWarning("SOAP Plan section is mostly empty");
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating SOAP note");
            return false;
        }
    }

    public async Task<Guid> SaveSoapNoteAsync(
        Guid encounterId,
        SoapNoteDto soapNote,
        Guid staffId,
        DateTime? examinationDate = null,
        CancellationToken cancellationToken = default)
    {
        // Валидация
        var isValid = await ValidateSoapNoteAsync(soapNote, cancellationToken);
        if (!isValid)
            throw new ArgumentException("Invalid SOAP note structure", nameof(soapNote));

        var encounter = await _context.Encounters
            .Include(e => e.Patient)
            .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new ArgumentException($"Encounter {encounterId} not found", nameof(encounterId));

        // Формируем StructuredData из SOAP
        var structuredData = new
        {
            templateType = "ProgressNote",
            soap = new
            {
                subjective = soapNote.Subjective != null ? new
                {
                    complaints = soapNote.Subjective.Complaints,
                    historyOfPresentIllness = soapNote.Subjective.HistoryOfPresentIllness,
                    pastMedicalHistory = soapNote.Subjective.PastMedicalHistory,
                    allergies = soapNote.Subjective.Allergies,
                    currentMedications = soapNote.Subjective.CurrentMedications,
                    socialHistory = soapNote.Subjective.SocialHistory
                } : null,
                objective = soapNote.Objective != null ? new
                {
                    vitalSigns = soapNote.Objective.VitalSigns,
                    physicalExamination = soapNote.Objective.PhysicalExamination,
                    labResults = soapNote.Objective.LabResults,
                    imagingResults = soapNote.Objective.ImagingResults
                } : null,
                assessment = soapNote.Assessment != null ? new
                {
                    primaryDiagnosis = soapNote.Assessment.PrimaryDiagnosis,
                    secondaryDiagnoses = soapNote.Assessment.SecondaryDiagnoses,
                    clinicalImpression = soapNote.Assessment.ClinicalImpression,
                    progressAssessment = soapNote.Assessment.ProgressAssessment
                } : null,
                plan = soapNote.Plan != null ? new
                {
                    medications = soapNote.Plan.Medications,
                    procedures = soapNote.Plan.Procedures,
                    recommendations = soapNote.Plan.Recommendations,
                    monitoring = soapNote.Plan.Monitoring,
                    patientEducation = soapNote.Plan.PatientEducation
                } : null
            }
        };

        // Извлекаем основной диагноз для быстрого доступа
        var primaryDiagnosis = soapNote.Assessment?.PrimaryDiagnosis;

        var document = new ClinicalDocument
        {
            EncounterId = encounterId,
            StaffId = staffId,
            Title = "Дневниковая запись (SOAP)",
            DocumentType = ClinicalDocumentType.ProgressNote,
            TemplateType = "ProgressNote",
            ExaminationDate = examinationDate ?? DateTime.UtcNow,
            StructuredData = JsonSerializer.Serialize(structuredData),
            PrimaryDiagnosisICD10 = primaryDiagnosis?.ICD10Code,
            PrimaryDiagnosisDescription = primaryDiagnosis?.ICD10Description,
            // Извлекаем витальные показатели для быстрого доступа
            BloodPressureSystolic = soapNote.Objective?.VitalSigns?.BloodPressureSystolic,
            BloodPressureDiastolic = soapNote.Objective?.VitalSigns?.BloodPressureDiastolic,
            HeartRate = soapNote.Objective?.VitalSigns?.HeartRate,
            Temperature = soapNote.Objective?.VitalSigns?.Temperature,
            RespiratoryRate = soapNote.Objective?.VitalSigns?.RespiratoryRate,
            SpO2 = soapNote.Objective?.VitalSigns?.SpO2
        };

        _context.ClinicalDocuments.Add(document);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Saved SOAP note as ClinicalDocument {DocumentId} for Encounter {EncounterId}",
            document.Id, encounterId);

        return document.Id;
    }

    public async Task<SoapNoteDto?> GetSoapNoteAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        var document = await _context.ClinicalDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId && !d.IsDeleted, cancellationToken);

        if (document == null || document.TemplateType != "ProgressNote")
            return null;

        try
        {
            var structuredData = JsonSerializer.Deserialize<Dictionary<string, object>>(document.StructuredData);
            if (structuredData == null || !structuredData.ContainsKey("soap"))
                return null;

            var soapData = JsonSerializer.Deserialize<Dictionary<string, object>>(
                structuredData["soap"].ToString() ?? "{}");

            if (soapData == null)
                return null;

            var soapNote = new SoapNoteDto();

            // Десериализуем каждую секцию
            if (soapData.ContainsKey("subjective"))
            {
                soapNote.Subjective = JsonSerializer.Deserialize<SoapSubjectiveDto>(
                    soapData["subjective"].ToString() ?? "{}");
            }

            if (soapData.ContainsKey("objective"))
            {
                soapNote.Objective = JsonSerializer.Deserialize<SoapObjectiveDto>(
                    soapData["objective"].ToString() ?? "{}");
            }

            if (soapData.ContainsKey("assessment"))
            {
                soapNote.Assessment = JsonSerializer.Deserialize<SoapAssessmentDto>(
                    soapData["assessment"].ToString() ?? "{}");
            }

            if (soapData.ContainsKey("plan"))
            {
                soapNote.Plan = JsonSerializer.Deserialize<SoapPlanDto>(
                    soapData["plan"].ToString() ?? "{}");
            }

            return soapNote;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deserializing SOAP note from document {DocumentId}", documentId);
            return null;
        }
    }

    public async Task<bool> ValidateInitialAssessmentAsync(
        Dictionary<string, object> assessmentData,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Базовая валидация структуры Initial Assessment
            if (assessmentData == null || !assessmentData.Any())
                return false;

            // Проверяем наличие ключевых полей
            var requiredFields = new[] { "complaints", "anamnesis", "examination" };
            var hasRequiredFields = requiredFields.Any(field => 
                assessmentData.ContainsKey(field) && 
                assessmentData[field] != null);

            return hasRequiredFields;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating Initial Assessment");
            return false;
        }
    }

    public async Task<Guid> SaveInitialAssessmentAsync(
        Guid encounterId,
        Dictionary<string, object> assessmentData,
        Guid staffId,
        DateTime? examinationDate = null,
        CancellationToken cancellationToken = default)
    {
        // Валидация
        var isValid = await ValidateInitialAssessmentAsync(assessmentData, cancellationToken);
        if (!isValid)
            throw new ArgumentException("Invalid Initial Assessment structure", nameof(assessmentData));

        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new ArgumentException($"Encounter {encounterId} not found", nameof(encounterId));

        // Формируем StructuredData
        var structuredData = new Dictionary<string, object>
        {
            ["templateType"] = "InitialAssessment",
            ["assessment"] = assessmentData
        };

        var document = new ClinicalDocument
        {
            EncounterId = encounterId,
            StaffId = staffId,
            Title = "Первичный осмотр",
            DocumentType = ClinicalDocumentType.SOAPNote,
            TemplateType = "InitialAssessment",
            ExaminationDate = examinationDate ?? DateTime.UtcNow,
            StructuredData = JsonSerializer.Serialize(structuredData)
        };

        _context.ClinicalDocuments.Add(document);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Saved Initial Assessment as ClinicalDocument {DocumentId} for Encounter {EncounterId}",
            document.Id, encounterId);

        return document.Id;
    }
}







