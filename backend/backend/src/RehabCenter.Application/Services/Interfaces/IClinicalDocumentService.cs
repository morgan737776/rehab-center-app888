using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Core.Enums;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс сервиса для работы с клиническими документами
/// </summary>
public interface IClinicalDocumentService
{
    /// <summary>
    /// Создать новый клинический документ
    /// </summary>
    Task<ClinicalDocumentDto> CreateAsync(CreateClinicalDocumentDto dto, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить документ по ID
    /// </summary>
    Task<ClinicalDocumentDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить все документы для случая обслуживания
    /// </summary>
    Task<IEnumerable<ClinicalDocumentDto>> GetByEncounterIdAsync(Guid encounterId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить текущую версию документа
    /// </summary>
    Task<ClinicalDocumentDto?> GetCurrentVersionAsync(Guid documentId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить все версии документа
    /// </summary>
    Task<IEnumerable<ClinicalDocumentDto>> GetVersionsAsync(Guid documentId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Обновить документ (создает новую версию)
    /// </summary>
    Task<ClinicalDocumentDto> UpdateAsync(Guid id, UpdateClinicalDocumentDto dto, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Подписать документ
    /// </summary>
    Task<ClinicalDocumentDto> SignAsync(SignClinicalDocumentDto dto, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Поиск документов по тексту (full-text search)
    /// </summary>
    Task<IEnumerable<ClinicalDocumentDto>> SearchAsync(string searchText, Guid? patientId = null, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить все документы с фильтрами (для группировки по пациентам)
    /// </summary>
    Task<IEnumerable<ClinicalDocumentDto>> GetAllAsync(
        Guid? patientId = null,
        Guid? staffId = null,
        ClinicalDocumentType? documentType = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        bool? isSigned = null,
        string? searchText = null,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Создать документ из шаблона умного осмотра (Smart Assessment)
    /// </summary>
    Task<ClinicalDocumentDto> CreateFromTemplateAsync(
        Guid templateId,
        Guid encounterId,
        string structuredDataJson,
        List<Guid>? attachmentIds,
        Guid currentUserId,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить последние значения из предыдущего осмотра пациента
    /// Используется для копирования данных в новый документ
    /// </summary>
    Task<LastDocumentValuesDto?> GetLastValuesAsync(Guid patientId, Guid? excludeDocumentId = null, CancellationToken cancellationToken = default);
}

