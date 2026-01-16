using RehabCenter.Application.DTOs.Clinical;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы с шаблонами документов
/// V4.0: Smart Templates - валидация и сохранение структурированных документов
/// </summary>
public interface IDocumentTemplateService
{
    /// <summary>
    /// Валидировать SOAP-дневник по JSON-схеме
    /// </summary>
    Task<bool> ValidateSoapNoteAsync(SoapNoteDto soapNote, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохранить SOAP-дневник как ClinicalDocument
    /// </summary>
    Task<Guid> SaveSoapNoteAsync(
        Guid encounterId,
        SoapNoteDto soapNote,
        Guid staffId,
        DateTime? examinationDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить SOAP-дневник из ClinicalDocument
    /// </summary>
    Task<SoapNoteDto?> GetSoapNoteAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Валидировать Initial Assessment по JSON-схеме
    /// </summary>
    Task<bool> ValidateInitialAssessmentAsync(
        Dictionary<string, object> assessmentData,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохранить Initial Assessment как ClinicalDocument
    /// </summary>
    Task<Guid> SaveInitialAssessmentAsync(
        Guid encounterId,
        Dictionary<string, object> assessmentData,
        Guid staffId,
        DateTime? examinationDate = null,
        CancellationToken cancellationToken = default);
}







