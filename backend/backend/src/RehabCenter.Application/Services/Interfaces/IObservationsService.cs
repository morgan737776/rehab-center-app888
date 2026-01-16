using RehabCenter.Application.DTOs.Clinical;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы с клиническими наблюдениями (Vitals, Lab, Exam, Scale)
/// V4.0: Structured Data Capture
/// </summary>
public interface IObservationsService
{
    /// <summary>
    /// Записать витальные показатели
    /// </summary>
    Task<ClinicalObservationDto> RecordVitalsAsync(
        Guid encounterId,
        VitalsDto vitals,
        Guid performerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить историю витальных показателей для пациента
    /// </summary>
    Task<List<ClinicalObservationDto>> GetVitalsHistoryAsync(
        Guid patientId,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Записать лабораторный результат
    /// </summary>
    Task<ClinicalObservationDto> RecordLabResultAsync(
        Guid encounterId,
        LabResultDto labResult,
        Guid performerId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Записать произвольное наблюдение
    /// </summary>
    Task<ClinicalObservationDto> RecordObservationAsync(
        Guid encounterId,
        string category,
        string code,
        object value,
        Guid performerId,
        DateTime? effectiveDateTime = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить наблюдения для Encounter
    /// </summary>
    Task<List<ClinicalObservationDto>> GetObservationsByEncounterAsync(
        Guid encounterId,
        string? category = null,
        CancellationToken cancellationToken = default);
}







