using RehabCenter.Application.Events;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы с инвентарем (склад, материалы, лекарства)
/// Используется для списания материалов/лекарств при выполнении назначений
/// </summary>
public interface IInventoryService
{
    /// <summary>
    /// Списать лекарство из инвентаря при выполнении назначения
    /// </summary>
    /// <param name="drugId">ID лекарства</param>
    /// <param name="quantity">Количество</param>
    /// <param name="orderId">ID назначения</param>
    /// <param name="executionId">ID выполнения назначения</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Успешность операции</returns>
    Task<bool> DeductDrugFromInventoryAsync(
        Guid drugId,
        int quantity,
        Guid orderId,
        Guid executionId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Списать материалы для услуги при выполнении назначения
    /// </summary>
    /// <param name="serviceId">ID услуги</param>
    /// <param name="quantity">Количество</param>
    /// <param name="orderId">ID назначения</param>
    /// <param name="executionId">ID выполнения назначения</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Успешность операции</returns>
    Task<bool> DeductMaterialsForServiceAsync(
        Guid serviceId,
        int quantity,
        Guid orderId,
        Guid executionId,
        CancellationToken cancellationToken = default);
}

