using RehabCenter.Application.Events;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы с биллингом (счета, оплаты)
/// Используется для создания счетов при завершении случаев обслуживания
/// </summary>
public interface IBillingService
{
    /// <summary>
    /// Создать счет для завершенного случая обслуживания
    /// </summary>
    /// <param name="encounterCompletedEvent">Событие завершения случая обслуживания</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>ID созданного счета</returns>
    Task<Guid> CreateBillForEncounterAsync(
        EncounterCompletedEvent encounterCompletedEvent,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Создать позицию счета (InvoiceItem) для платной услуги
    /// </summary>
    /// <param name="encounterId">ID случая обслуживания</param>
    /// <param name="appointmentId">ID назначения (опционально)</param>
    /// <param name="serviceId">ID услуги</param>
    /// <param name="servicePrice">Цена услуги</param>
    /// <param name="description">Описание позиции</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>ID созданной позиции счета или null, если услуга уже была начислена</returns>
    Task<Guid?> CreateInvoiceItemAsync(
        Guid encounterId,
        Guid? appointmentId,
        Guid serviceId,
        decimal servicePrice,
        string description,
        CancellationToken cancellationToken = default);
}

