using System.Text.Json;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с клиническими назначениями (CPOE)
/// Включает автоматическое создание выполнений назначений для медсестер
/// </summary>
public class ClinicalOrderService : IClinicalOrderService
{
    private readonly RehabCenterDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<ClinicalOrderService> _logger;
    private readonly IAuditService _auditService;
    private readonly IOrderExecutionService _orderExecutionService;
    private readonly IDrugInteractionService? _drugInteractionService;

    public ClinicalOrderService(
        RehabCenterDbContext context,
        IMapper mapper,
        ILogger<ClinicalOrderService> logger,
        IAuditService auditService,
        IOrderExecutionService orderExecutionService,
        IDrugInteractionService? drugInteractionService = null)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
        _auditService = auditService;
        _orderExecutionService = orderExecutionService;
        _drugInteractionService = drugInteractionService;
    }

    public async Task<ClinicalOrderDto> CreateAsync(CreateClinicalOrderDto dto, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        // Валидация: проверяем существование Encounter
        var encounter = await _context.Encounters
            .Include(e => e.Patient)
            .FirstOrDefaultAsync(e => e.Id == dto.EncounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new InvalidOperationException($"Encounter with ID {dto.EncounterId} not found");

        // Валидация: нельзя создавать назначение для подписанного Encounter
        if (encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot create order for signed Encounter.");

        // Валидация: проверяем существование врача
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.Id == dto.StaffId && !s.IsDeleted, cancellationToken);

        if (staff == null)
            throw new InvalidOperationException($"Staff with ID {dto.StaffId} not found");

        // Валидация в зависимости от типа назначения
        switch (dto.Type)
        {
            case OrderType.Medication:
                if (!dto.DrugId.HasValue && string.IsNullOrEmpty(dto.MedicationDetails))
                    throw new InvalidOperationException("Medication order requires either DrugId or MedicationDetails");
                break;

            case OrderType.Procedure:
                if (!dto.ServiceId.HasValue)
                    throw new InvalidOperationException("Procedure order requires ServiceId");
                break;

            case OrderType.Lab:
                if (string.IsNullOrEmpty(dto.LabTestCode))
                    throw new InvalidOperationException("Lab order requires LabTestCode");
                break;
        }

        // Валидация Drug, если указан
        Drug? drug = null;
        if (dto.DrugId.HasValue)
        {
            drug = await _context.Drugs
                .FirstOrDefaultAsync(d => d.Id == dto.DrugId.Value && !d.IsDeleted, cancellationToken);

            if (drug is null)
                throw new InvalidOperationException($"Drug with ID {dto.DrugId.Value} not found");
            
            // ⭐ SMART REHAB CORE v4.0: Валидация рецепта для рецептурных препаратов
            // После проверки на null выше, drug гарантированно не null в этом блоке
            if (dto.Type == OrderType.Medication && drug.IsPrescriptionRequired)
            {
                if (string.IsNullOrWhiteSpace(dto.RecipeNumber))
                {
                    throw new InvalidOperationException(
                        $"Препарат '{drug.Name}' требует рецепта. Пожалуйста, укажите номер рецепта.");
                }
                
                // Валидация формата рецепта (если есть стандарт)
                // Пример: "РЕЦ-XXXXXX" или просто проверка на непустоту
                if (dto.RecipeNumber != null && dto.RecipeNumber.Length < 3)
                {
                    throw new InvalidOperationException("Номер рецепта должен содержать минимум 3 символа.");
                }
            }
        }

        // Валидация Service, если указан
        if (dto.ServiceId.HasValue)
        {
            var service = await _context.Services
                .FirstOrDefaultAsync(s => s.Id == dto.ServiceId.Value && !s.IsDeleted, cancellationToken);

            if (service == null)
                throw new InvalidOperationException($"Service with ID {dto.ServiceId.Value} not found");
        }

        // ⭐ ПРОВЕРКА ЛЕКАРСТВЕННЫХ ВЗАИМОДЕЙСТВИЙ (DDI) для лекарственных назначений
        if (dto.Type == OrderType.Medication && dto.DrugId.HasValue && _drugInteractionService != null)
        {
            var interactions = await _drugInteractionService.CheckInteractionsForNewOrderAsync(
                dto.DrugId.Value,
                dto.EncounterId,
                encounter.PatientId,
                cancellationToken);

            if (interactions.Any())
            {
                // Блокируем создание назначения при критических взаимодействиях
                var criticalInteractions = interactions.Where(i => 
                    i.SeverityLevel?.Equals("Critical", StringComparison.OrdinalIgnoreCase) == true).ToList();

                if (criticalInteractions.Any())
                {
                    var interactionMessages = string.Join("; ", criticalInteractions.Select(i => 
                        $"{i.Drug1Name} + {i.Drug2Name}: {i.Description}"));

                    _logger.LogWarning(
                        "Попытка создать назначение с критическим взаимодействием лекарств. " +
                        "Encounter: {EncounterId}, Drug: {DrugId}, Interactions: {Interactions}",
                        dto.EncounterId, dto.DrugId.Value, interactionMessages);

                    // МОДУЛЬ 4: QualityIncident уже создан в DrugInteractionService.CheckInteractionsForNewOrderAsync
                    // Здесь только блокируем создание назначения

                    throw new InvalidOperationException(
                        $"⚠️ КРИТИЧЕСКОЕ ВЗАИМОДЕЙСТВИЕ ЛЕКАРСТВ: {interactionMessages}. " +
                        "Назначение невозможно. Пожалуйста, выберите другой препарат или проконсультируйтесь с врачом. " +
                        "Инцидент качества создан автоматически.");
                }

                // Логируем предупреждения для Major/Moderate взаимодействий
                var warnings = interactions.Where(i => 
                    i.SeverityLevel?.Equals("Major", StringComparison.OrdinalIgnoreCase) == true ||
                    i.SeverityLevel?.Equals("Moderate", StringComparison.OrdinalIgnoreCase) == true).ToList();

                if (warnings.Any())
                {
                    var warningMessages = string.Join("; ", warnings.Select(i => 
                        $"{i.Drug1Name} + {i.Drug2Name}: {i.Description}"));

                    _logger.LogWarning(
                        "Предупреждение о взаимодействии лекарств при создании назначения. " +
                        "Encounter: {EncounterId}, Drug: {DrugId}, Warnings: {Warnings}",
                        dto.EncounterId, dto.DrugId.Value, warningMessages);

                    // В будущем можно добавить флаг для разрешения создания при предупреждении
                    // Пока только логируем
                }
            }
        }

        // ⭐ SMART REHAB CORE v4.0: Определяем, нужен ли рецепт
        bool requiresRecipe = false;
        if (dto.Type == OrderType.Medication && dto.DrugId.HasValue && drug is not null)
        {
            requiresRecipe = drug.IsPrescriptionRequired;
        }

        var order = new ClinicalOrder
        {
            EncounterId = dto.EncounterId,
            StaffId = dto.StaffId,
            Type = dto.Type,
            DrugId = dto.DrugId,
            MedicationDetails = dto.MedicationDetails,
            ServiceId = dto.ServiceId,
            LabTestCode = dto.LabTestCode,
            LabTestName = dto.LabTestName,
            Instructions = dto.Instructions,
            Status = OrderStatus.Ordered,
            Priority = dto.Priority,
            StartDate = dto.StartDate ?? DateTime.UtcNow,
            EndDate = dto.EndDate,
            CreatedAt = DateTime.UtcNow,
            // ⭐ SMART REHAB CORE v4.0: Поля для рецепта
            RecipeNumber = dto.RecipeNumber,
            RecipeIssueDate = requiresRecipe ? DateTime.UtcNow : null,
            RecipeIssuedByStaffId = requiresRecipe ? currentUserId : null
        };

        await _context.ClinicalOrders.AddAsync(order, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("ClinicalOrder {OrderId} created for Encounter {EncounterId} by User {UserId}",
            order.Id, order.EncounterId, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Create",
            entityType: nameof(ClinicalOrder),
            entityId: order.Id.ToString(),
            description: $"Created order {order.Type} for encounter {encounter.Id}",
            cancellationToken: cancellationToken);

        // ⭐ АВТОМАТИЧЕСКОЕ СОЗДАНИЕ ВЫПОЛНЕНИЙ НАЗНАЧЕНИЙ
        if (dto.AutoCreateExecutions)
        {
            await CreateOrderExecutionsAsync(order, dto, cancellationToken);
        }

        // Получаем созданное назначение с навигационными свойствами и статистикой
        var createdOrder = await GetOrderWithDetailsAsync(order.Id, cancellationToken);

        return createdOrder;
    }

    public async Task<ClinicalOrderDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await GetOrderWithDetailsAsync(id, cancellationToken);
    }

    public async Task<IEnumerable<ClinicalOrderDto>> GetByEncounterIdAsync(Guid encounterId, CancellationToken cancellationToken = default)
    {
        var orders = await _context.ClinicalOrders
            .Include(o => o.Staff)
            .Include(o => o.Drug)
            .Include(o => o.Service)
            .Include(o => o.CancelledByStaff)
            .Include(o => o.Executions)
            .AsNoTracking()
            .Where(o => o.EncounterId == encounterId && !o.IsDeleted)
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);

        return orders.Select(o => MapToDtoWithStatistics(o));
    }

    public async Task<IEnumerable<ClinicalOrderDto>> GetActiveByPatientIdAsync(Guid patientId, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var orders = await _context.ClinicalOrders
            .Include(o => o.Staff)
            .Include(o => o.Drug)
            .Include(o => o.Service)
            .Include(o => o.Encounter)
                .ThenInclude(e => e.Patient)
            .Include(o => o.Executions)
            .AsNoTracking()
            .AsSplitQuery() // ✅ ЭТАП 2: Оптимизация N+1 - глубокие ThenInclude
            .Where(o => o.Encounter.PatientId == patientId 
                && !o.IsDeleted
                && o.Status == OrderStatus.Ordered
                && (o.EndDate == null || o.EndDate > now))
            .OrderByDescending(o => o.Priority)
            .ThenBy(o => o.StartDate)
            .ToListAsync(cancellationToken);

        return orders.Select(o => MapToDtoWithStatistics(o));
    }

    public async Task<ClinicalOrderDto> UpdateAsync(Guid id, UpdateClinicalOrderDto dto, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var order = await _context.ClinicalOrders
            .Include(o => o.Encounter)
            .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted, cancellationToken);

        if (order == null)
            throw new KeyNotFoundException($"ClinicalOrder with ID {id} not found");

        // Нельзя изменять отмененное или выполненное назначение
        if (order.Status == OrderStatus.Cancelled || order.Status == OrderStatus.Completed)
            throw new InvalidOperationException($"Cannot modify order with status {order.Status}.");

        // Нельзя изменять назначение для подписанного Encounter
        if (order.Encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot modify order for signed Encounter.");

        // Обновляем поля
        if (dto.Status.HasValue)
        {
            // Валидация перехода статусов
            if (!IsValidStatusTransition(order.Status, dto.Status.Value))
                throw new InvalidOperationException($"Invalid status transition from {order.Status} to {dto.Status.Value}");

            order.Status = dto.Status.Value;
        }

        if (dto.Instructions != null)
            order.Instructions = dto.Instructions;

        if (dto.StartDate.HasValue)
            order.StartDate = dto.StartDate.Value;

        if (dto.EndDate.HasValue)
            order.EndDate = dto.EndDate.Value;

        order.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("ClinicalOrder {OrderId} updated by User {UserId}",
            order.Id, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Update",
            entityType: nameof(ClinicalOrder),
            entityId: order.Id.ToString(),
            description: $"Updated order: Status={dto.Status}, Instructions={dto.Instructions}",
            cancellationToken: cancellationToken);

        return await GetOrderWithDetailsAsync(order.Id, cancellationToken);
    }

    public async Task<bool> CancelAsync(CancelClinicalOrderDto dto, CancellationToken cancellationToken = default)
    {
        var order = await _context.ClinicalOrders
            .Include(o => o.Encounter)
            .FirstOrDefaultAsync(o => o.Id == dto.OrderId && !o.IsDeleted, cancellationToken);

        if (order == null)
            throw new KeyNotFoundException($"ClinicalOrder with ID {dto.OrderId} not found");

        if (order.Status == OrderStatus.Cancelled)
            throw new InvalidOperationException("Order is already cancelled.");

        if (order.Status == OrderStatus.Completed)
            throw new InvalidOperationException("Cannot cancel completed order.");

        // Проверяем существование врача
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.Id == dto.CancelledByStaffId && !s.IsDeleted, cancellationToken);

        if (staff == null)
            throw new InvalidOperationException($"Staff with ID {dto.CancelledByStaffId} not found");

        order.Status = OrderStatus.Cancelled;
        order.CancellationReason = dto.Reason;
        order.CancelledByStaffId = dto.CancelledByStaffId;
        order.CancelledAt = DateTime.UtcNow;
        order.UpdatedAt = DateTime.UtcNow;

        // Отменяем все невыполненные выполнения
        var pendingExecutions = await _context.OrderExecutions
            .Where(e => e.OrderId == order.Id 
                && !e.IsDeleted 
                && (e.Status == ExecutionStatus.Scheduled || e.Status == ExecutionStatus.InProgress))
            .ToListAsync(cancellationToken);

        foreach (var execution in pendingExecutions)
        {
            execution.Status = ExecutionStatus.Skipped;
            execution.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("ClinicalOrder {OrderId} cancelled by Staff {StaffId}. Reason: {Reason}",
            order.Id, dto.CancelledByStaffId, dto.Reason);

        // Аудит
        await _auditService.LogActionAsync(
            userId: dto.CancelledByStaffId.ToString(),
            action: "Cancel",
            entityType: nameof(ClinicalOrder),
            entityId: order.Id.ToString(),
            description: $"Order cancelled. Reason: {dto.Reason}",
            cancellationToken: cancellationToken);

        return true;
    }

    /// <summary>
    /// Получить назначение с деталями и статистикой
    /// </summary>
    private async Task<ClinicalOrderDto> GetOrderWithDetailsAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await _context.ClinicalOrders
            .Include(o => o.Staff)
            .Include(o => o.Drug)
            .Include(o => o.Service)
            .Include(o => o.CancelledByStaff)
            .Include(o => o.Executions)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted, cancellationToken);

        if (order == null)
            return null!;

        return MapToDtoWithStatistics(order);
    }

    /// <summary>
    /// Маппинг в DTO с добавлением статистики по выполнениям
    /// </summary>
    private ClinicalOrderDto MapToDtoWithStatistics(ClinicalOrder order)
    {
        var dto = _mapper.Map<ClinicalOrderDto>(order);

        var executions = order.Executions.Where(e => !e.IsDeleted).ToList();
        dto.TotalExecutions = executions.Count;
        dto.CompletedExecutions = executions.Count(e => e.Status == ExecutionStatus.Completed);
        dto.PendingExecutions = executions.Count(e => 
            e.Status == ExecutionStatus.Scheduled || e.Status == ExecutionStatus.InProgress);

        return dto;
    }

    /// <summary>
    /// Автоматическое создание выполнений назначений на основе паттерна
    /// </summary>
    private async Task CreateOrderExecutionsAsync(ClinicalOrder order, CreateClinicalOrderDto dto, CancellationToken cancellationToken)
    {
        if (order.EndDate == null || order.StartDate == null)
            return; // Нельзя создать выполнения без периода

        var executions = new List<OrderExecution>();
        var currentDate = dto.FirstExecutionDate ?? order.StartDate.Value;

        switch (dto.FrequencyPattern?.ToLower())
        {
            case "daily":
            case "раз в день":
                // Каждый день до EndDate
                while (currentDate <= order.EndDate)
                {
                    executions.Add(new OrderExecution
                    {
                        OrderId = order.Id,
                        ScheduledTime = currentDate,
                        Status = ExecutionStatus.Scheduled,
                        CreatedAt = DateTime.UtcNow
                    });
                    currentDate = currentDate.AddDays(1);
                }
                break;

            case "twice_daily":
            case "два раза в день":
                // Два раза в день (утром и вечером)
                while (currentDate <= order.EndDate)
                {
                    // Утренняя доза (9:00)
                    executions.Add(new OrderExecution
                    {
                        OrderId = order.Id,
                        ScheduledTime = currentDate.Date.AddHours(9),
                        Status = ExecutionStatus.Scheduled,
                        CreatedAt = DateTime.UtcNow
                    });

                    // Вечерняя доза (21:00)
                    if (currentDate.Date.AddHours(21) <= order.EndDate)
                    {
                        executions.Add(new OrderExecution
                        {
                            OrderId = order.Id,
                            ScheduledTime = currentDate.Date.AddHours(21),
                            Status = ExecutionStatus.Scheduled,
                            CreatedAt = DateTime.UtcNow
                        });
                    }

                    currentDate = currentDate.AddDays(1);
                }
                break;

            case "every_8_hours":
            case "каждые 8 часов":
                // Каждые 8 часов
                while (currentDate <= order.EndDate)
                {
                    executions.Add(new OrderExecution
                    {
                        OrderId = order.Id,
                        ScheduledTime = currentDate,
                        Status = ExecutionStatus.Scheduled,
                        CreatedAt = DateTime.UtcNow
                    });
                    currentDate = currentDate.AddHours(8);
                }
                break;

            default:
                // По умолчанию: по частоте дней (FrequencyDays)
                var frequencyDays = dto.FrequencyDays ?? 1;
                while (currentDate <= order.EndDate)
                {
                    executions.Add(new OrderExecution
                    {
                        OrderId = order.Id,
                        ScheduledTime = currentDate,
                        Status = ExecutionStatus.Scheduled,
                        CreatedAt = DateTime.UtcNow
                    });
                    currentDate = currentDate.AddDays(frequencyDays);
                }
                break;
        }

        if (executions.Any())
        {
            await _context.OrderExecutions.AddRangeAsync(executions, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Created {Count} order executions for Order {OrderId}",
                executions.Count, order.Id);
        }
    }

    /// <summary>
    /// Проверка валидности перехода статусов
    /// </summary>
    private static bool IsValidStatusTransition(OrderStatus current, OrderStatus next)
    {
        return current switch
        {
            OrderStatus.Ordered => next == OrderStatus.InProgress || next == OrderStatus.Cancelled,
            OrderStatus.InProgress => next == OrderStatus.Completed || next == OrderStatus.Cancelled,
            OrderStatus.Completed => false, // Нельзя изменить выполненное
            OrderStatus.Cancelled => false, // Нельзя изменить отмененное
            OrderStatus.Refused => false, // Нельзя изменить отказанное
            _ => false
        };
    }
}

