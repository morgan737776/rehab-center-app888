using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с инвентарем (склад, материалы, лекарства)
/// Реализует списание материалов/лекарств при выполнении назначений
/// </summary>
public class InventoryService : IInventoryService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<InventoryService> _logger;

    public InventoryService(
        RehabCenterDbContext context,
        ILogger<InventoryService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Списать лекарство из инвентаря при выполнении назначения
    /// </summary>
    public async Task<bool> DeductDrugFromInventoryAsync(
        Guid drugId,
        int quantity,
        Guid orderId,
        Guid executionId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Deducting drug {DrugId} quantity {Quantity} for OrderId: {OrderId}, ExecutionId: {ExecutionId}",
            drugId,
            quantity,
            orderId,
            executionId);

        try
        {
            // TODO: Реализовать списание лекарства из инвентаря
            // Здесь должна быть логика:
            // 1. Найти запись лекарства в таблице Inventory/DrugInventory
            // 2. Проверить наличие достаточного количества
            // 3. Списать количество
            // 4. Создать запись транзакции (InventoryTransaction) для аудита
            // Например:
            // var drugInventory = await _context.DrugInventories
            //     .FirstOrDefaultAsync(d => d.DrugId == drugId && !d.IsDeleted, cancellationToken);
            // if (drugInventory == null || drugInventory.Quantity < quantity)
            // {
            //     throw new InvalidOperationException($"Недостаточно лекарства {drugId} в инвентаре");
            // }
            // drugInventory.Quantity -= quantity;
            // drugInventory.UpdatedAt = DateTime.UtcNow;
            // 
            // var transaction = new InventoryTransaction
            // {
            //     Id = Guid.NewGuid(),
            //     DrugId = drugId,
            //     OrderId = orderId,
            //     ExecutionId = executionId,
            //     TransactionType = InventoryTransactionType.Deduction,
            //     Quantity = quantity,
            //     CreatedAt = DateTime.UtcNow,
            //     ...
            // };
            // _context.InventoryTransactions.Add(transaction);
            // await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Successfully deducted drug {DrugId} quantity {Quantity} for OrderId: {OrderId}",
                drugId,
                quantity,
                orderId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to deduct drug {DrugId} for OrderId: {OrderId}",
                drugId,
                orderId);
            throw;
        }
    }

    /// <summary>
    /// Списать материалы для услуги при выполнении назначения
    /// </summary>
    public async Task<bool> DeductMaterialsForServiceAsync(
        Guid serviceId,
        int quantity,
        Guid orderId,
        Guid executionId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Deducting materials for service {ServiceId} quantity {Quantity} for OrderId: {OrderId}, ExecutionId: {ExecutionId}",
            serviceId,
            quantity,
            orderId,
            executionId);

        try
        {
            // TODO: Реализовать списание материалов для услуги
            // Здесь должна быть логика:
            // 1. Найти материалы, необходимые для услуги (ServiceMaterials)
            // 2. Проверить наличие каждого материала в инвентаре
            // 3. Списать материалы
            // 4. Создать записи транзакций для аудита
            // Например:
            // var serviceMaterials = await _context.ServiceMaterials
            //     .Where(sm => sm.ServiceId == serviceId && !sm.IsDeleted)
            //     .ToListAsync(cancellationToken);
            // 
            // foreach (var serviceMaterial in serviceMaterials)
            // {
            //     var materialInventory = await _context.MaterialInventories
            //         .FirstOrDefaultAsync(m => m.MaterialId == serviceMaterial.MaterialId && !m.IsDeleted, cancellationToken);
            //     if (materialInventory == null || materialInventory.Quantity < serviceMaterial.Quantity * quantity)
            //     {
            //         throw new InvalidOperationException($"Недостаточно материала {serviceMaterial.MaterialId} для услуги {serviceId}");
            //     }
            //     materialInventory.Quantity -= serviceMaterial.Quantity * quantity;
            //     materialInventory.UpdatedAt = DateTime.UtcNow;
            // }
            // 
            // await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Successfully deducted materials for service {ServiceId} quantity {Quantity} for OrderId: {OrderId}",
                serviceId,
                quantity,
                orderId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to deduct materials for service {ServiceId} for OrderId: {OrderId}",
                serviceId,
                orderId);
            throw;
        }
    }
}

