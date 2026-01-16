using RehabCenter.Application.DTOs.Clinical;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс сервиса для работы с наборами назначений (Order Sets)
/// ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
/// </summary>
public interface IOrderSetService
{
    /// <summary>
    /// Получить доступные наборы назначений
    /// </summary>
    Task<List<OrderSetDto>> GetAvailableOrderSetsAsync(
        Guid? patientId = null,
        string? suggestedICD10Code = null,
        string? category = null,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить набор назначений по ID
    /// </summary>
    Task<OrderSetDto?> GetOrderSetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Создать новый набор назначений
    /// </summary>
    Task<OrderSetDto> CreateOrderSetAsync(
        CreateOrderSetDto dto,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Обновить набор назначений
    /// </summary>
    Task<OrderSetDto> UpdateOrderSetAsync(
        Guid id,
        UpdateOrderSetDto dto,
        Guid currentUserId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Удалить набор назначений
    /// </summary>
    Task<bool> DeleteOrderSetAsync(Guid id, Guid currentUserId, CancellationToken cancellationToken = default);

    /// <summary>
    /// ⭐ КЛЮЧЕВОЙ МЕТОД: Применить набор назначений к Encounter
    /// </summary>
    Task<List<ClinicalOrderDto>> ApplyOrderSetAsync(
        Guid orderSetId,
        Guid encounterId,
        Guid currentUserId,
        ApplyOrderSetOptions? options = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Опции для применения набора назначений
/// </summary>
public class ApplyOrderSetOptions
{
    /// <summary>
    /// Дата начала назначений (по умолчанию - текущее время)
    /// </summary>
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// Список ID элементов набора, которые нужно исключить при применении
    /// </summary>
    public List<Guid>? ExcludedItemIds { get; set; }
}

