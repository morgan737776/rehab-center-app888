using RehabCenter.Application.DTOs.Rehab;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы с Мультидисциплинарной Бригадой (МДБ)
/// </summary>
public interface IMdtService
{
    /// <summary>
    /// Создать встречу МДБ
    /// Создает встречу + Encounter + Бронирует слот в расписании врачей
    /// </summary>
    Task<MdtMeetingDto> CreateMeetingAsync(CreateMdtMeetingDto dto, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить встречу МДБ по ID
    /// </summary>
    Task<MdtMeetingDto> GetMeetingAsync(Guid meetingId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить все встречи МДБ для эпизода реабилитации
    /// </summary>
    Task<List<MdtMeetingDto>> GetMeetingsByCycleAsync(Guid cycleId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновить встречу МДБ
    /// </summary>
    Task<MdtMeetingDto> UpdateMeetingAsync(Guid meetingId, UpdateMdtMeetingDto dto, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Подписать протокол МДБ
    /// </summary>
    Task<MdtMeetingDto> SignProtocolAsync(Guid meetingId, Guid signedByStaffId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сгенерировать официальный бланк "Протокол МДБ" (ГОСТ/Минздрав)
    /// </summary>
    Task<byte[]> GenerateProtocolAsync(Guid meetingId, string format = "pdf", CancellationToken cancellationToken = default);
}

