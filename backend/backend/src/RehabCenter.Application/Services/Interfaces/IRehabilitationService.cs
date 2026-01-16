using RehabCenter.Application.DTOs.Rehabilitation;
using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы с курсами реабилитации и автоматизацией
/// </summary>
public interface IRehabilitationService
{
    /// <summary>
    /// Создать курс реабилитации из программы с автоматическим созданием назначений
    /// </summary>
    Task<RehabilitationCourseDto> CreateCourseFromProgramAsync(
        Guid patientId,
        Guid programId,
        DateTime startDate,
        bool autoSchedule = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Автоматически создать назначения из программы реабилитации
    /// </summary>
    Task<List<Appointment>> CreateAppointmentsFromProgramAsync(
        Guid courseId,
        Guid programId,
        DateTime startDate,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Рекомендовать программы реабилитации на основе диагноза и МКФ
    /// </summary>
    Task<List<RehabProgramRecommendationDto>> RecommendProgramsAsync(
        Guid patientId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить соответствие назначений программе реабилитации
    /// </summary>
    Task<ProgramComplianceCheckDto> CheckProgramComplianceAsync(
        Guid courseId,
        CancellationToken cancellationToken = default);
}

