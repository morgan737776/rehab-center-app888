using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Core.Enums;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс сервиса для работы со случаями обслуживания (Encounter)
/// </summary>
public interface IEncounterService
{
    /// <summary>
    /// Создать новый случай обслуживания
    /// </summary>
    Task<EncounterDto> CreateAsync(CreateEncounterDto dto, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить случай обслуживания по ID
    /// </summary>
    Task<EncounterDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить все случаи обслуживания для пациента
    /// </summary>
    Task<IEnumerable<EncounterDto>> GetByPatientIdAsync(Guid patientId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить активные случаи обслуживания для врача
    /// </summary>
    Task<IEnumerable<EncounterDto>> GetActiveByStaffIdAsync(Guid staffId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить все случаи обслуживания (с опциональными фильтрами)
    /// </summary>
    Task<IEnumerable<EncounterDto>> GetAllAsync(Guid? staffId = null, EncounterStatus? status = null, int? limit = null, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Обновить случай обслуживания
    /// </summary>
    Task<EncounterDto> UpdateAsync(Guid id, UpdateEncounterDto dto, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Начать случай обслуживания (статус -> InProgress)
    /// </summary>
    Task<EncounterDto> StartAsync(Guid id, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Завершить случай обслуживания (статус -> Completed)
    /// </summary>
    Task<EncounterDto> CompleteAsync(Guid id, DateTime? endTime, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Подписать случай обслуживания (статус -> Signed)
    /// </summary>
    Task<EncounterDto> SignAsync(Guid id, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Отменить случай обслуживания
    /// </summary>
    Task<bool> CancelAsync(Guid id, string reason, Guid currentUserId, CancellationToken cancellationToken = default);
}

