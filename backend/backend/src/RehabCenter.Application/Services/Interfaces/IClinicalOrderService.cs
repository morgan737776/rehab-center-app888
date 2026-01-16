using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Core.Enums;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс сервиса для работы с клиническими назначениями
/// </summary>
public interface IClinicalOrderService
{
    /// <summary>
    /// Создать новое назначение
    /// </summary>
    Task<ClinicalOrderDto> CreateAsync(CreateClinicalOrderDto dto, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить назначение по ID
    /// </summary>
    Task<ClinicalOrderDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить все назначения для случая обслуживания
    /// </summary>
    Task<IEnumerable<ClinicalOrderDto>> GetByEncounterIdAsync(Guid encounterId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить активные назначения для пациента
    /// </summary>
    Task<IEnumerable<ClinicalOrderDto>> GetActiveByPatientIdAsync(Guid patientId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Обновить назначение
    /// </summary>
    Task<ClinicalOrderDto> UpdateAsync(Guid id, UpdateClinicalOrderDto dto, Guid currentUserId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Отменить назначение
    /// </summary>
    Task<bool> CancelAsync(CancelClinicalOrderDto dto, CancellationToken cancellationToken = default);
}

/// <summary>
/// Интерфейс сервиса для работы с листом назначений (OrderExecution)
/// </summary>
public interface IOrderExecutionService
{
    /// <summary>
    /// Получить выполнение назначения по ID
    /// </summary>
    Task<OrderExecutionDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить все выполнения для назначения
    /// </summary>
    Task<IEnumerable<OrderExecutionDto>> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Получить лист назначений для медсестры (фильтр по дате и статусу)
    /// </summary>
    Task<IEnumerable<OrderExecutionDto>> GetExecutionListAsync(OrderExecutionFilterDto filter, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Отметить назначение как выполненное
    /// </summary>
    Task<OrderExecutionDto> ExecuteAsync(ExecuteOrderDto dto, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Создать выполнение назначения
    /// </summary>
    Task<OrderExecutionDto> CreateAsync(CreateOrderExecutionDto dto, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Пропустить выполнение назначения
    /// </summary>
    Task<OrderExecutionDto> SkipAsync(Guid executionId, Guid staffId, string? reason, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Отказано пациентом
    /// </summary>
    Task<OrderExecutionDto> RefuseAsync(Guid executionId, Guid staffId, string? reason, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Массовое выполнение назначений (для медсестер)
    /// </summary>
    Task<BatchExecuteResultDto> BatchExecuteAsync(BatchExecuteOrderDto dto, CancellationToken cancellationToken = default);
}

