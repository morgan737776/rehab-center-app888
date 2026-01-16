using RehabCenter.Application.DTOs.Clinical;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс сервиса для работы с диагнозами в рамках Encounter
/// </summary>
public interface IEncounterDiagnosisService
{
    /// <summary>
    /// Создать диагноз для случая обслуживания
    /// </summary>
    Task<EncounterDiagnosisDto> CreateAsync(CreateEncounterDiagnosisDto dto, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить диагноз по ID
    /// </summary>
    Task<EncounterDiagnosisDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить все диагнозы для случая обслуживания
    /// </summary>
    Task<IEnumerable<EncounterDiagnosisDto>> GetByEncounterIdAsync(Guid encounterId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Обновить диагноз
    /// </summary>
    Task<EncounterDiagnosisDto> UpdateAsync(Guid id, UpdateEncounterDiagnosisDto dto, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Удалить диагноз
    /// </summary>
    Task<bool> DeleteAsync(Guid id, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Установить основной диагноз (снимает основной статус с других диагнозов этого Encounter)
    /// </summary>
    Task<EncounterDiagnosisDto> SetPrimaryAsync(Guid id, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// Получить активный список проблем пациента (Problem List)
    /// </summary>
    Task<List<DiagnosisDto>> GetActiveProblemsAsync(Guid patientId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// Добавить проблему в список или обновить существующую
    /// </summary>
    Task<DiagnosisDto> AddToProblemListAsync(Guid patientId, AddProblemToListDto dto, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
    /// Разрешить проблему (пометить как неактивную)
    /// </summary>
    Task<bool> ResolveProblemAsync(Guid problemId, Guid currentUserId, CancellationToken cancellationToken = default);
}

