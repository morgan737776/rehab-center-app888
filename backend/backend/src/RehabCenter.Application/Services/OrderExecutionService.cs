using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;
using DotNetCore.CAP;
using RehabCenter.Application.Events;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с листом назначений (OrderExecution)
/// Используется медсестрами для отметки выполнения назначений
/// </summary>
public class OrderExecutionService : IOrderExecutionService
{
    private readonly RehabCenterDbContext _context;
    private readonly IMapper _mapper;
    private readonly ILogger<OrderExecutionService> _logger;
    private readonly IAuditService _auditService;
    private readonly ICapPublisher? _capPublisher;

    public OrderExecutionService(
        RehabCenterDbContext context,
        IMapper mapper,
        ILogger<OrderExecutionService> logger,
        IAuditService auditService,
        ICapPublisher? capPublisher = null)
    {
        _context = context;
        _mapper = mapper;
        _logger = logger;
        _auditService = auditService;
        _capPublisher = capPublisher;
    }

    public async Task<OrderExecutionDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var execution = await _context.OrderExecutions
            .Include(e => e.Order)
                .ThenInclude(o => o.Encounter)
                    .ThenInclude(e => e.Patient)
            .Include(e => e.ExecutedByStaff)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id && !e.IsDeleted, cancellationToken);

        if (execution == null)
            return null;

        var dto = _mapper.Map<OrderExecutionDto>(execution);
        dto.OrderInstructions = execution.Order.Instructions;
        return dto;
    }

    public async Task<IEnumerable<OrderExecutionDto>> GetByOrderIdAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var executions = await _context.OrderExecutions
            .Include(e => e.Order)
            .Include(e => e.ExecutedByStaff)
            .AsNoTracking()
            .Where(e => e.OrderId == orderId && !e.IsDeleted)
            .OrderBy(e => e.ScheduledTime)
            .ToListAsync(cancellationToken);

        return executions.Select(e =>
        {
            var dto = _mapper.Map<OrderExecutionDto>(e);
            dto.OrderInstructions = e.Order.Instructions;
            return dto;
        });
    }

    public async Task<IEnumerable<OrderExecutionDto>> GetExecutionListAsync(OrderExecutionFilterDto filter, CancellationToken cancellationToken = default)
    {
        // Используем Join для безопасного доступа к Order без циклических ссылок
        var query = _context.OrderExecutions
            .AsNoTracking()
            .Join(_context.ClinicalOrders.Where(o => !o.IsDeleted),
                e => e.OrderId,
                o => o.Id,
                (e, o) => new { Execution = e, Order = o })
            .Where(x => !x.Execution.IsDeleted);

        // Фильтр по медсестре
        if (filter.StaffId.HasValue)
        {
            query = query.Where(x => x.Execution.ExecutedByStaffId == filter.StaffId.Value || x.Execution.ExecutedByStaffId == null);
        }

        // Фильтр по дате
        if (filter.DateFrom.HasValue)
            query = query.Where(x => x.Execution.ScheduledTime >= filter.DateFrom.Value);

        if (filter.DateTo.HasValue)
            query = query.Where(x => x.Execution.ScheduledTime <= filter.DateTo.Value);

        // Фильтр по статусу
        if (filter.Status.HasValue)
            query = query.Where(x => x.Execution.Status == filter.Status.Value);

        // Фильтр по типу назначения
        if (filter.OrderType.HasValue)
        {
            query = query.Where(x => x.Order.Type == filter.OrderType.Value);
        }

        // Для листа назначений обычно показываем только запланированные и в процессе
        if (!filter.Status.HasValue && !filter.OrderType.HasValue && !filter.DateFrom.HasValue && !filter.DateTo.HasValue)
        {
            // По умолчанию показываем назначения на сегодня и завтра
            var today = DateTime.UtcNow.Date;
            var tomorrow = today.AddDays(1);
            query = query.Where(x => x.Execution.ScheduledTime.Date >= today && x.Execution.ScheduledTime.Date <= tomorrow);
        }

        // Загружаем Staff для ExecutedByStaffName
        var staffIds = await query
            .Where(x => x.Execution.ExecutedByStaffId.HasValue)
            .Select(x => x.Execution.ExecutedByStaffId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);

        var staffDict = staffIds.Any()
            ? await _context.Staff
                .AsNoTracking()
                .Where(s => staffIds.Contains(s.Id) && !s.IsDeleted)
                .Select(s => new
                {
                    s.Id,
                    Name = $"{s.LastName} {s.FirstName} {s.MiddleName}".Trim()
                })
                .ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken)
            : new Dictionary<Guid, string>();

        // Используем проекцию для безопасного доступа к Order без циклических ссылок
        var executionData = await query
            .Select(x => new
            {
                Execution = new
                {
                    x.Execution.Id,
                    x.Execution.OrderId,
                    x.Execution.ScheduledTime,
                    x.Execution.ExecutedTime,
                    x.Execution.Status,
                    x.Execution.ExecutedByStaffId,
                    x.Execution.Notes,
                    x.Execution.Result,
                    x.Execution.IsSigned,
                    x.Execution.SignedAt,
                    x.Execution.CreatedAt
                },
                Order = new
                {
                    x.Order.Id,
                    x.Order.EncounterId,
                    x.Order.Priority,
                    x.Order.Type,
                    x.Order.Instructions,
                    x.Order.Details,
                    x.Order.DrugId,
                    x.Order.ServiceId
                }
            })
            .OrderBy(x => x.Execution.ScheduledTime)
            .ThenBy(x => x.Order.Priority)
            .ToListAsync(cancellationToken);

        // Загружаем Patient отдельно для каждого Encounter, чтобы избежать проблемы с PatientId1
        var executionEncounterIds = executionData.Select(x => x.Order.EncounterId).Where(id => id != Guid.Empty).Distinct().ToList();
        var encounters = executionEncounterIds.Any()
            ? await _context.Encounters
                .AsNoTracking()
                .Include(enc => enc.Patient)
                .Where(enc => executionEncounterIds.Contains(enc.Id))
                .Select(enc => new
                {
                    enc.Id,
                    PatientId = enc.PatientId,
                    PatientName = enc.Patient != null 
                        ? $"{enc.Patient.LastName} {enc.Patient.FirstName} {enc.Patient.MiddleName}".Trim() 
                        : null
                })
                .ToDictionaryAsync(enc => enc.Id, enc => (enc.PatientId, enc.PatientName), cancellationToken)
            : new Dictionary<Guid, (Guid PatientId, string? PatientName)>();

        // Маппим в DTO вручную для избежания циклических ссылок
        return executionData.Select(x =>
        {
            var e = x.Execution;
            var o = x.Order;
            
            var dto = new OrderExecutionDto
            {
                Id = e.Id,
                OrderId = e.OrderId,
                ScheduledTime = e.ScheduledTime,
                ExecutedTime = e.ExecutedTime,
                Status = e.Status,
                ExecutedByStaffId = e.ExecutedByStaffId,
                ExecutedByStaffName = e.ExecutedByStaffId.HasValue && staffDict.TryGetValue(e.ExecutedByStaffId.Value, out var staffName)
                    ? staffName
                    : string.Empty,
                Notes = e.Notes,
                Result = e.Result,
                IsSigned = e.IsSigned,
                SignedAt = e.SignedAt,
                CreatedAt = e.CreatedAt,
                OrderInstructions = o.Instructions ?? string.Empty
            };
            
            return dto;
        });
    }

    public async Task<OrderExecutionDto> ExecuteAsync(ExecuteOrderDto dto, CancellationToken cancellationToken = default)
    {
        var execution = await _context.OrderExecutions
            .Include(e => e.Order)
                .ThenInclude(o => o.Encounter)
            .FirstOrDefaultAsync(e => e.Id == dto.ExecutionId && !e.IsDeleted, cancellationToken);

        if (execution == null)
            throw new KeyNotFoundException($"OrderExecution with ID {dto.ExecutionId} not found");

        // Валидация: нельзя выполнить уже выполненное назначение
        if (execution.Status == ExecutionStatus.Completed)
            throw new InvalidOperationException("Order execution is already completed.");

        // Валидация: нельзя выполнить пропущенное или отказанное
        if (execution.Status == ExecutionStatus.Skipped || execution.Status == ExecutionStatus.Refused)
            throw new InvalidOperationException($"Cannot execute order with status {execution.Status}.");

        // Валидация: проверяем существование медсестры
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.Id == dto.ExecutedByStaffId && !s.IsDeleted, cancellationToken);

        if (staff == null)
            throw new InvalidOperationException($"Staff with ID {dto.ExecutedByStaffId} not found");

        // Валидация: нельзя выполнить назначение для подписанного Encounter
        if (execution.Order.Encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot execute order for signed Encounter.");

        // Обновляем выполнение
        execution.Status = ExecutionStatus.Completed;
        execution.ExecutedTime = dto.ExecutedTime;
        execution.ExecutedByStaffId = dto.ExecutedByStaffId;
        execution.Notes = dto.Notes;
        execution.Result = dto.Result;
        execution.IsSigned = dto.IsSigned;
        execution.SignedAt = dto.IsSigned ? DateTime.UtcNow : null;
        execution.UpdatedAt = DateTime.UtcNow;

        // Проверяем, все ли выполнения назначения выполнены
        var allExecutions = await _context.OrderExecutions
            .Where(e => e.OrderId == execution.OrderId && !e.IsDeleted)
            .ToListAsync(cancellationToken);

        var allCompleted = allExecutions.All(e => 
            e.Status == ExecutionStatus.Completed || 
            e.Status == ExecutionStatus.Skipped || 
            e.Status == ExecutionStatus.Refused);

        // Если все выполнения завершены, обновляем статус назначения
        if (allCompleted && execution.Order.Status == OrderStatus.InProgress)
        {
            execution.Order.Status = OrderStatus.Completed;
            execution.Order.UpdatedAt = DateTime.UtcNow;

            _logger.LogInformation("All executions completed for Order {OrderId}. Order status updated to Completed.",
                execution.OrderId);
        }

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("OrderExecution {ExecutionId} executed by Staff {StaffId}",
            execution.Id, dto.ExecutedByStaffId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: dto.ExecutedByStaffId.ToString(),
            action: "Execute",
            entityType: nameof(OrderExecution),
            entityId: execution.Id.ToString(),
            description: $"Order execution completed. ExecutedTime={dto.ExecutedTime}, Notes={dto.Notes}",
            cancellationToken: cancellationToken);

        // Получаем обновленное выполнение для публикации события
        var updatedExecution = await _context.OrderExecutions
            .Include(e => e.Order)
                .ThenInclude(o => o.Encounter)
                    .ThenInclude(e => e.Patient)
            .Include(e => e.Order)
                .ThenInclude(o => o.Drug)
            .Include(e => e.Order)
                .ThenInclude(o => o.Service)
            .Include(e => e.ExecutedByStaff)
            .FirstOrDefaultAsync(e => e.Id == execution.Id, cancellationToken);

        // Публикуем событие через CAP (Outbox Pattern)
        if (_capPublisher != null && updatedExecution != null && execution.Status == ExecutionStatus.Completed)
        {
            var orderExecutedEvent = new ClinicalOrderExecutedEvent
            {
                OrderId = updatedExecution.OrderId,
                ExecutionId = updatedExecution.Id,
                EncounterId = updatedExecution.Order.EncounterId,
                PatientId = updatedExecution.Order.Encounter.PatientId,
                OrderType = updatedExecution.Order.Type,
                DrugId = updatedExecution.Order.DrugId,
                DrugName = updatedExecution.Order.Drug?.Name,
                ServiceId = updatedExecution.Order.ServiceId,
                ServiceName = updatedExecution.Order.Service?.Name,
                Instructions = updatedExecution.Order.Instructions,
                Quantity = 1, // Можно расширить для учета количества
                ExecutedTime = updatedExecution.ExecutedTime ?? DateTime.UtcNow,
                ExecutedByStaffId = updatedExecution.ExecutedByStaffId ?? Guid.Empty,
                ExecutedByStaffName = updatedExecution.ExecutedByStaff?.FullName ?? string.Empty,
                Notes = updatedExecution.Notes,
                ExecutedAt = DateTime.UtcNow
            };

            // Публикуем событие через CAP (Outbox Pattern)
            await _capPublisher.PublishAsync("clinical.order.executed", orderExecutedEvent, cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Published clinical.order.executed event for OrderId: {OrderId}, ExecutionId: {ExecutionId} via CAP Outbox",
                updatedExecution.OrderId,
                updatedExecution.Id);
        }

        var result = _mapper.Map<OrderExecutionDto>(updatedExecution!);
        result.OrderInstructions = updatedExecution!.Order.Instructions;
        return result;
    }

    public async Task<OrderExecutionDto> CreateAsync(CreateOrderExecutionDto dto, CancellationToken cancellationToken = default)
    {
        // Валидация: проверяем существование назначения
        var order = await _context.ClinicalOrders
            .Include(o => o.Encounter)
            .FirstOrDefaultAsync(o => o.Id == dto.OrderId && !o.IsDeleted, cancellationToken);

        if (order == null)
            throw new InvalidOperationException($"ClinicalOrder with ID {dto.OrderId} not found");

        // Валидация: нельзя создавать выполнение для подписанного Encounter
        if (order.Encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot create execution for signed Encounter.");

        // Валидация: нельзя создавать выполнение для отмененного назначения
        if (order.Status == OrderStatus.Cancelled)
            throw new InvalidOperationException("Cannot create execution for cancelled order.");

        var execution = new OrderExecution
        {
            OrderId = dto.OrderId,
            ScheduledTime = dto.ScheduledTime,
            Status = ExecutionStatus.Scheduled,
            Notes = dto.Notes,
            CreatedAt = DateTime.UtcNow
        };

        await _context.OrderExecutions.AddAsync(execution, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("OrderExecution {ExecutionId} created for Order {OrderId}",
            execution.Id, dto.OrderId);

        // Получаем созданное выполнение
        var createdExecution = await _context.OrderExecutions
            .Include(e => e.Order)
                .ThenInclude(o => o.Encounter)
                    .ThenInclude(e => e.Patient)
            .Include(e => e.ExecutedByStaff)
            .FirstOrDefaultAsync(e => e.Id == execution.Id, cancellationToken);

        var result = _mapper.Map<OrderExecutionDto>(createdExecution!);
        result.OrderInstructions = createdExecution!.Order.Instructions;
        return result;
    }

    /// <summary>
    /// Пропустить выполнение назначения
    /// </summary>
    public async Task<OrderExecutionDto> SkipAsync(Guid executionId, Guid staffId, string? reason, CancellationToken cancellationToken = default)
    {
        var execution = await _context.OrderExecutions
            .Include(e => e.Order)
            .FirstOrDefaultAsync(e => e.Id == executionId && !e.IsDeleted, cancellationToken);

        if (execution == null)
            throw new KeyNotFoundException($"OrderExecution with ID {executionId} not found");

        if (execution.Status == ExecutionStatus.Completed)
            throw new InvalidOperationException("Cannot skip completed execution.");

        execution.Status = ExecutionStatus.Skipped;
        execution.Notes = reason;
        execution.ExecutedByStaffId = staffId;
        execution.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("OrderExecution {ExecutionId} skipped by Staff {StaffId}. Reason: {Reason}",
            execution.Id, staffId, reason);

        var updatedExecution = await _context.OrderExecutions
            .Include(e => e.Order)
                .ThenInclude(o => o.Encounter)
                    .ThenInclude(e => e.Patient)
            .Include(e => e.ExecutedByStaff)
            .FirstOrDefaultAsync(e => e.Id == execution.Id, cancellationToken);

        var result = _mapper.Map<OrderExecutionDto>(updatedExecution!);
        result.OrderInstructions = updatedExecution!.Order.Instructions;
        return result;
    }

    /// <summary>
    /// Отказано пациентом
    /// </summary>
    public async Task<OrderExecutionDto> RefuseAsync(Guid executionId, Guid staffId, string? reason, CancellationToken cancellationToken = default)
    {
        var execution = await _context.OrderExecutions
            .Include(e => e.Order)
            .FirstOrDefaultAsync(e => e.Id == executionId && !e.IsDeleted, cancellationToken);

        if (execution == null)
            throw new KeyNotFoundException($"OrderExecution with ID {executionId} not found");

        if (execution.Status == ExecutionStatus.Completed)
            throw new InvalidOperationException("Cannot refuse completed execution.");

        execution.Status = ExecutionStatus.Refused;
        execution.Notes = $"Refused by patient. Reason: {reason}";
        execution.ExecutedByStaffId = staffId;
        execution.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("OrderExecution {ExecutionId} refused by patient. Recorded by Staff {StaffId}",
            execution.Id, staffId);

        var updatedExecution = await _context.OrderExecutions
            .Include(e => e.Order)
                .ThenInclude(o => o.Encounter)
                    .ThenInclude(e => e.Patient)
            .Include(e => e.ExecutedByStaff)
            .FirstOrDefaultAsync(e => e.Id == execution.Id, cancellationToken);

        var result = _mapper.Map<OrderExecutionDto>(updatedExecution!);
        result.OrderInstructions = updatedExecution!.Order.Instructions;
        return result;
    }

    /// <summary>
    /// Массовое выполнение назначений (для медсестер)
    /// Позволяет отметить несколько назначений как выполненные одним запросом
    /// </summary>
    public async Task<BatchExecuteResultDto> BatchExecuteAsync(BatchExecuteOrderDto dto, CancellationToken cancellationToken = default)
    {
        if (dto.ExecutionIds == null || !dto.ExecutionIds.Any())
            throw new ArgumentException("ExecutionIds list cannot be empty", nameof(dto));

        // Валидация: проверяем существование медсестры
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.Id == dto.ExecutedByStaffId && !s.IsDeleted, cancellationToken);

        if (staff == null)
            throw new InvalidOperationException($"Staff with ID {dto.ExecutedByStaffId} not found");

        var result = new BatchExecuteResultDto();
        var executedTime = dto.ExecutedTime ?? DateTime.UtcNow;

        // Загружаем все выполнения одним запросом
        var executions = await _context.OrderExecutions
            .Include(e => e.Order)
                .ThenInclude(o => o.Encounter)
            .Where(e => dto.ExecutionIds.Contains(e.Id) && !e.IsDeleted)
            .ToListAsync(cancellationToken);

        var executionIdsSet = executions.Select(e => e.Id).ToHashSet();
        var missingIds = dto.ExecutionIds.Where(id => !executionIdsSet.Contains(id)).ToList();

        // Добавляем ошибки для отсутствующих выполнений
        foreach (var missingId in missingIds)
        {
            result.Errors[missingId] = "OrderExecution not found";
            result.ErrorCount++;
        }

        // Обрабатываем каждое выполнение
        var ordersToCheck = new HashSet<Guid>(); // Для проверки завершения назначений

        foreach (var execution in executions)
        {
            try
            {
                // Валидация: нельзя выполнить уже выполненное назначение
                if (execution.Status == ExecutionStatus.Completed)
                {
                    result.Errors[execution.Id] = "Order execution is already completed";
                    result.ErrorCount++;
                    continue;
                }

                // Валидация: нельзя выполнить пропущенное или отказанное
                if (execution.Status == ExecutionStatus.Skipped || execution.Status == ExecutionStatus.Refused)
                {
                    result.Errors[execution.Id] = $"Cannot execute order with status {execution.Status}";
                    result.ErrorCount++;
                    continue;
                }

                // Валидация: нельзя выполнить назначение для подписанного Encounter
                if (execution.Order.Encounter.Status == EncounterStatus.Signed)
                {
                    result.Errors[execution.Id] = "Cannot execute order for signed Encounter";
                    result.ErrorCount++;
                    continue;
                }

                // Обновляем выполнение
                execution.Status = ExecutionStatus.Completed;
                execution.ExecutedTime = executedTime;
                execution.ExecutedByStaffId = dto.ExecutedByStaffId;
                execution.Notes = dto.Notes ?? execution.Notes; // Используем общие примечания, если не указаны индивидуальные
                execution.IsSigned = dto.IsSigned;
                execution.SignedAt = dto.IsSigned ? DateTime.UtcNow : null;
                execution.UpdatedAt = DateTime.UtcNow;

                ordersToCheck.Add(execution.OrderId);

                _logger.LogInformation("OrderExecution {ExecutionId} marked for batch execution by Staff {StaffId}",
                    execution.Id, dto.ExecutedByStaffId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing OrderExecution {ExecutionId} in batch", execution.Id);
                result.Errors[execution.Id] = ex.Message;
                result.ErrorCount++;
            }
        }

        // Сохраняем все изменения одним батчем
        if (result.SuccessCount > 0)
        {
            await _context.SaveChangesAsync(cancellationToken);

            // Проверяем, все ли выполнения для каждого назначения завершены
            foreach (var orderId in ordersToCheck)
            {
                var allExecutions = await _context.OrderExecutions
                    .Where(e => e.OrderId == orderId && !e.IsDeleted)
                    .ToListAsync(cancellationToken);

                var allCompleted = allExecutions.All(e =>
                    e.Status == ExecutionStatus.Completed ||
                    e.Status == ExecutionStatus.Skipped ||
                    e.Status == ExecutionStatus.Refused);

                if (allCompleted)
                {
                    var order = await _context.ClinicalOrders
                        .FirstOrDefaultAsync(o => o.Id == orderId && !o.IsDeleted, cancellationToken);

                    if (order != null && order.Status == OrderStatus.InProgress)
                    {
                        order.Status = OrderStatus.Completed;
                        order.UpdatedAt = DateTime.UtcNow;

                        _logger.LogInformation("All executions completed for Order {OrderId}. Order status updated to Completed.",
                            orderId);
                    }
                }
            }

            // Сохраняем изменения статусов назначений
            await _context.SaveChangesAsync(cancellationToken);
        }

        // Загружаем успешно выполненные назначения для возврата
        var successfulExecutionIds = executions
            .Where(e => !result.Errors.ContainsKey(e.Id))
            .Select(e => e.Id)
            .ToList();

        if (successfulExecutionIds.Any())
        {
            var successfulExecutions = await _context.OrderExecutions
                .Include(e => e.Order)
                    .ThenInclude(o => o.Encounter)
                        .ThenInclude(e => e.Patient)
                .Include(e => e.ExecutedByStaff)
                .Where(e => successfulExecutionIds.Contains(e.Id))
                .ToListAsync(cancellationToken);

            result.SuccessfulExecutions = successfulExecutions.Select(e =>
            {
                var dto = _mapper.Map<OrderExecutionDto>(e);
                dto.OrderInstructions = e.Order.Instructions;
                return dto;
            }).ToList();

            result.SuccessCount = result.SuccessfulExecutions.Count;
        }

        // Аудит массового выполнения
        await _auditService.LogActionAsync(
            userId: dto.ExecutedByStaffId.ToString(),
            action: "BatchExecute",
            entityType: nameof(OrderExecution),
            entityId: string.Join(",", dto.ExecutionIds),
            description: $"Batch executed {result.SuccessCount} order executions. Errors: {result.ErrorCount}",
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "Batch execution completed: {SuccessCount} successful, {ErrorCount} errors",
            result.SuccessCount, result.ErrorCount);

        return result;
    }
}

