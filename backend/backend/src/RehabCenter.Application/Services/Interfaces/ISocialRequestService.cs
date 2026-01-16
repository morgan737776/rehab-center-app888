using RehabCenter.Application.DTOs.Rehab;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для управления социальными заявками
/// </summary>
public interface ISocialRequestService
{
    /// <summary>
    /// Создать заявку
    /// </summary>
    Task<SocialRequestDto> CreateRequestAsync(CreateSocialRequestDto dto, Guid userId);
    
    /// <summary>
    /// Получить заявку по ID
    /// </summary>
    Task<SocialRequestDto> GetRequestAsync(Guid requestId);
    
    /// <summary>
    /// Получить все заявки пациента
    /// </summary>
    Task<List<SocialRequestDto>> GetRequestsByPatientAsync(Guid patientId);
    
    /// <summary>
    /// Обновить заявку
    /// </summary>
    Task<SocialRequestDto> UpdateRequestAsync(Guid requestId, UpdateSocialRequestDto dto);
    
    /// <summary>
    /// Отправить заявку (изменить статус на Submitted)
    /// </summary>
    Task<SocialRequestDto> SubmitRequestAsync(Guid requestId, Guid userId);
    
    /// <summary>
    /// Одобрить заявку (только для админов)
    /// </summary>
    Task<SocialRequestDto> ApproveRequestAsync(Guid requestId, Guid userId);
    
    /// <summary>
    /// Отклонить заявку
    /// </summary>
    Task<SocialRequestDto> RejectRequestAsync(Guid requestId, Guid userId, string? reason = null);
}



