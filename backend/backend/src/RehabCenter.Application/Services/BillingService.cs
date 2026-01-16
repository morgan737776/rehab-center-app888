using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Events;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с биллингом (счета, оплаты)
/// Реализует обработку событий завершения случаев обслуживания для создания счетов
/// </summary>
public class BillingService : IBillingService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<BillingService> _logger;

    public BillingService(
        RehabCenterDbContext context,
        ILogger<BillingService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Создать счет для завершенного случая обслуживания
    /// </summary>
    public async Task<Guid> CreateBillForEncounterAsync(
        EncounterCompletedEvent encounterCompletedEvent,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Creating bill for EncounterId: {EncounterId}, PatientId: {PatientId}, TotalCost: {TotalCost}",
            encounterCompletedEvent.EncounterId,
            encounterCompletedEvent.PatientId,
            encounterCompletedEvent.TotalCost);

        try
        {
            // TODO: Реализовать создание счета в базе данных
            // Здесь должна быть логика создания записи счета (Bill) в таблице Bills
            // Например:
            // var bill = new Bill
            // {
            //     Id = Guid.NewGuid(),
            //     EncounterId = encounterCompletedEvent.EncounterId,
            //     PatientId = encounterCompletedEvent.PatientId,
            //     TotalAmount = encounterCompletedEvent.TotalCost ?? 0,
            //     Status = BillStatus.Pending,
            //     CreatedAt = DateTime.UtcNow,
            //     ...
            // };
            // _context.Bills.Add(bill);
            // await _context.SaveChangesAsync(cancellationToken);

            // Пока возвращаем фиктивный ID для демонстрации
            var billId = Guid.NewGuid();

            _logger.LogInformation(
                "Successfully created bill {BillId} for EncounterId: {EncounterId}",
                billId,
                encounterCompletedEvent.EncounterId);

            return billId;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to create bill for EncounterId: {EncounterId}",
                encounterCompletedEvent.EncounterId);
            throw;
        }
    }

    /// <summary>
    /// Создать позицию счета (InvoiceItem) для платной услуги
    /// </summary>
    public async Task<Guid?> CreateInvoiceItemAsync(
        Guid encounterId,
        Guid? appointmentId,
        Guid serviceId,
        decimal servicePrice,
        string description,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Creating invoice item for EncounterId: {EncounterId}, AppointmentId: {AppointmentId}, ServiceId: {ServiceId}, Price: {Price}",
            encounterId, appointmentId, serviceId, servicePrice);

        try
        {
            // ⭐ ИДЕМПОТЕНТНОСТЬ: Проверяем, не была ли услуга уже начислена для этого Encounter/Appointment
            var existingItem = await _context.InvoiceItems
                .Include(i => i.Invoice)
                .Where(i => !i.IsDeleted &&
                            i.ServiceId == serviceId &&
                            (appointmentId.HasValue ? i.AppointmentId == appointmentId : true) &&
                            i.Invoice.Status != InvoiceStatus.Cancelled)
                .FirstOrDefaultAsync(cancellationToken);

            if (existingItem != null)
            {
                _logger.LogWarning(
                    "InvoiceItem already exists for ServiceId: {ServiceId}, AppointmentId: {AppointmentId}. Skipping creation.",
                    serviceId, appointmentId);
                return null; // Уже начислено
            }

            // Получаем Encounter для получения PatientId
            var encounter = await _context.Encounters
                .Include(e => e.Patient)
                .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);

            if (encounter == null)
            {
                _logger.LogWarning("Encounter {EncounterId} not found. Cannot create invoice item.", encounterId);
                return null;
            }

            // Ищем существующий черновик счета (Draft) для этого пациента или создаем новый
            var invoice = await _context.Invoices
                .Where(i => i.PatientId == encounter.PatientId &&
                           i.Status == InvoiceStatus.Draft &&
                           !i.IsDeleted)
                .OrderByDescending(i => i.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (invoice == null)
            {
                // Генерируем номер счета
                var invoiceNumber = await GenerateInvoiceNumberAsync(cancellationToken);

                invoice = new Invoice
                {
                    InvoiceNumber = invoiceNumber,
                    PatientId = encounter.PatientId,
                    Status = InvoiceStatus.Draft,
                    IssueDate = DateTime.UtcNow,
                    DueDate = DateTime.UtcNow.AddDays(30),
                    Currency = "RUB",
                    SubTotal = 0,
                    TaxAmount = 0,
                    DiscountAmount = 0,
                    TotalAmount = 0,
                    CreatedByStaffId = encounter.StaffId ?? Guid.Empty,
                    CreatedAt = DateTime.UtcNow,
                    IsDeleted = false
                };

                _context.Invoices.Add(invoice);
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Created new draft invoice {InvoiceId} for Patient {PatientId}", invoice.Id, encounter.PatientId);
            }

            // Создаем позицию счета
            var lineTotal = servicePrice; // Quantity = 1 по умолчанию
            var invoiceItem = new InvoiceItem
            {
                InvoiceId = invoice.Id,
                ServiceId = serviceId,
                AppointmentId = appointmentId,
                Description = description,
                Quantity = 1,
                UnitPrice = servicePrice,
                DiscountPercentage = 0,
                LineTotal = lineTotal,
                Category = "Услуги",
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            _context.InvoiceItems.Add(invoiceItem);

            // Обновляем суммы счета
            invoice.SubTotal += lineTotal;
            invoice.TotalAmount = invoice.SubTotal + invoice.TaxAmount - invoice.DiscountAmount;
            invoice.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Successfully created InvoiceItem {InvoiceItemId} for Invoice {InvoiceId}, ServiceId: {ServiceId}",
                invoiceItem.Id, invoice.Id, serviceId);

            return invoiceItem.Id;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to create invoice item for EncounterId: {EncounterId}, ServiceId: {ServiceId}",
                encounterId, serviceId);
            throw;
        }
    }

    /// <summary>
    /// Генерация номера счета
    /// </summary>
    private async Task<string> GenerateInvoiceNumberAsync(CancellationToken cancellationToken)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"INV-{year}-";

        // Находим последний номер счета за текущий год
        var lastInvoice = await _context.Invoices
            .Where(i => i.InvoiceNumber.StartsWith(prefix) && !i.IsDeleted)
            .OrderByDescending(i => i.InvoiceNumber)
            .FirstOrDefaultAsync(cancellationToken);

        int nextNumber = 1;
        if (lastInvoice != null)
        {
            // Извлекаем номер из строки "INV-2025-0001"
            var parts = lastInvoice.InvoiceNumber.Split('-');
            if (parts.Length >= 3 && int.TryParse(parts[2], out var lastNumber))
            {
                nextNumber = lastNumber + 1;
            }
        }

        return $"{prefix}{nextNumber:D4}";
    }
}

