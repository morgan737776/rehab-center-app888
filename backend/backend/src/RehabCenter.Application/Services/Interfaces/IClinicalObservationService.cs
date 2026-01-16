using RehabCenter.Application.DTOs.Clinical;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс сервиса для работы с клиническими наблюдениями
/// ⭐ РЕЖИМ ОБХОД (Ward Round Mode v4.1)
/// </summary>
public interface IClinicalObservationService
{
    /// <summary>
    /// Создать клиническое наблюдение
    /// </summary>
    Task<ClinicalObservationDto> CreateAsync(
        CreateClinicalObservationDto dto,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить наблюдение по ID
    /// </summary>
    Task<ClinicalObservationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить наблюдения пациента
    /// </summary>
    Task<List<ClinicalObservationDto>> GetByPatientIdAsync(
        Guid patientId,
        DateTime? startDate = null,
        DateTime? endDate = null,
        string? observationType = null,
        CancellationToken cancellationToken = default);
}

