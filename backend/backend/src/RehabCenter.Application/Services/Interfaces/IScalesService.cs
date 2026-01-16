using RehabCenter.Application.DTOs.Clinical;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы со шкалами реабилитации
/// V4.0: Structured Data Capture для шкал (Barthel, Rankin, Rivermead, FIM, и т.д.)
/// </summary>
public interface IScalesService
{
    /// <summary>
    /// Рассчитать балл по шкале на основе ответов
    /// </summary>
    Task<ScaleScoreResult> CalculateScoreAsync(
        string scaleType,
        Dictionary<string, object> answers,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохранить оценку по шкале
    /// </summary>
    Task<RehabScaleAssessmentDto> SaveAssessmentAsync(
        Guid encounterId,
        string scaleType,
        Dictionary<string, object> answers,
        Guid assessorId,
        DateTime? assessmentDate = null,
        string? comments = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить историю оценок по шкале для пациента
    /// </summary>
    Task<List<RehabScaleAssessmentDto>> GetAssessmentHistoryAsync(
        Guid patientId,
        string? scaleType = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить последнюю оценку по шкале для Encounter
    /// </summary>
    Task<RehabScaleAssessmentDto?> GetLatestAssessmentAsync(
        Guid encounterId,
        string scaleType,
        CancellationToken cancellationToken = default);
}







