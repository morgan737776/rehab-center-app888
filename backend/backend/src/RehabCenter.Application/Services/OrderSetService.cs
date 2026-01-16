using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.DTOs.Clinical;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities.Clinical;
using RehabCenter.Core.Enums;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с наборами назначений (Order Sets)
/// ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
/// </summary>
public class OrderSetService : IOrderSetService
{
    private readonly RehabCenterDbContext _context;
    private readonly IClinicalOrderService _orderService;
    private readonly IMapper _mapper;
    private readonly ILogger<OrderSetService> _logger;
    private readonly IAuditService _auditService;

    public OrderSetService(
        RehabCenterDbContext context,
        IClinicalOrderService orderService,
        IMapper mapper,
        ILogger<OrderSetService> logger,
        IAuditService auditService)
    {
        _context = context;
        _orderService = orderService;
        _mapper = mapper;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<List<OrderSetDto>> GetAvailableOrderSetsAsync(
        Guid? patientId = null,
        string? suggestedICD10Code = null,
        string? category = null,
        Guid? currentUserId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.OrderSets
            .Include(os => os.CreatedByStaff)
            .Include(os => os.Items.Where(i => !i.IsDeleted))
                .ThenInclude(item => item.Drug)
            .Include(os => os.Items)
                .ThenInclude(item => item.Service)
            .Where(os => !os.IsDeleted);

        // Фильтр: глобальные или созданные текущим пользователем
        if (currentUserId.HasValue)
        {
            query = query.Where(os => os.IsGlobal || os.CreatedByStaffId == currentUserId.Value);
        }
        else
        {
            query = query.Where(os => os.IsGlobal);
        }

        // Фильтр по предложенному МКБ-10 коду
        if (!string.IsNullOrEmpty(suggestedICD10Code))
        {
            query = query.Where(os => 
                os.SuggestedICD10Code == suggestedICD10Code ||
                os.SuggestedICD10Code == null); // Также показываем наборы без привязки к диагнозу
        }

        // Фильтр по категории
        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(os => os.Category == category);
        }

        var orderSets = await query
            .OrderByDescending(os => os.UsageCount)
            .ThenBy(os => os.Name)
            .ToListAsync(cancellationToken);

        return orderSets.Select(os => _mapper.Map<OrderSetDto>(os)).ToList();
    }

    public async Task<OrderSetDto?> GetOrderSetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var orderSet = await _context.OrderSets
            .Include(os => os.CreatedByStaff)
            .Include(os => os.Items.Where(i => !i.IsDeleted))
                .ThenInclude(item => item.Drug)
            .Include(os => os.Items)
                .ThenInclude(item => item.Service)
            .AsNoTracking()
            .FirstOrDefaultAsync(os => os.Id == id && !os.IsDeleted, cancellationToken);

        if (orderSet == null)
            return null;

        return _mapper.Map<OrderSetDto>(orderSet);
    }

    public async Task<OrderSetDto> CreateOrderSetAsync(
        CreateOrderSetDto dto,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var orderSet = new OrderSet
        {
            Name = dto.Name,
            Description = dto.Description,
            Category = dto.Category,
            SuggestedICD10Code = dto.SuggestedICD10Code,
            IsGlobal = dto.IsGlobal,
            CreatedByStaffId = dto.IsGlobal ? null : currentUserId,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Добавляем элементы набора
        foreach (var itemDto in dto.Items.OrderBy(i => i.SortOrder))
        {
            var item = new OrderSetItem
            {
                OrderSetId = orderSet.Id,
                OrderType = itemDto.OrderType,
                DrugId = itemDto.DrugId,
                ServiceId = itemDto.ServiceId,
                LabTestCode = itemDto.LabTestCode,
                LabTestName = itemDto.LabTestName,
                Instructions = itemDto.Instructions,
                SortOrder = itemDto.SortOrder,
                IsRequired = itemDto.IsRequired,
                Priority = itemDto.Priority,
                DefaultStartDateOffset = itemDto.DefaultStartDateOffset,
                DefaultDurationDays = itemDto.DefaultDurationDays,
                MedicationDetails = itemDto.MedicationDetails,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            orderSet.Items.Add(item);
        }

        _context.OrderSets.Add(orderSet);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "OrderSet {OrderSetId} created by User {UserId} with {ItemsCount} items",
            orderSet.Id, currentUserId, dto.Items.Count);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Create",
            entityType: nameof(OrderSet),
            entityId: orderSet.Id.ToString(),
            description: $"Created OrderSet: {dto.Name}",
            cancellationToken: cancellationToken);

        return _mapper.Map<OrderSetDto>(orderSet);
    }

    public async Task<OrderSetDto> UpdateOrderSetAsync(
        Guid id,
        UpdateOrderSetDto dto,
        Guid currentUserId,
        CancellationToken cancellationToken = default)
    {
        var orderSet = await _context.OrderSets
            .Include(os => os.Items)
            .FirstOrDefaultAsync(os => os.Id == id && !os.IsDeleted, cancellationToken);

        if (orderSet == null)
            throw new KeyNotFoundException($"OrderSet with ID {id} not found");

        // Проверка прав доступа
        if (!orderSet.IsGlobal && orderSet.CreatedByStaffId != currentUserId)
            throw new UnauthorizedAccessException("You don't have permission to update this OrderSet");

        // Обновляем поля
        if (!string.IsNullOrEmpty(dto.Name))
            orderSet.Name = dto.Name;

        if (dto.Description != null)
            orderSet.Description = dto.Description;

        if (dto.Category != null)
            orderSet.Category = dto.Category;

        if (dto.SuggestedICD10Code != null)
            orderSet.SuggestedICD10Code = dto.SuggestedICD10Code;

        if (dto.IsGlobal.HasValue)
            orderSet.IsGlobal = dto.IsGlobal.Value;

        // Обновляем элементы (если предоставлены)
        if (dto.Items != null)
        {
            // Удаляем старые элементы (мягкое удаление)
            foreach (var oldItem in orderSet.Items)
            {
                oldItem.IsDeleted = true;
                oldItem.DeletedAt = DateTime.UtcNow;
            }

            // Добавляем новые элементы
            foreach (var itemDto in dto.Items.OrderBy(i => i.SortOrder))
            {
                var item = new OrderSetItem
                {
                    OrderSetId = orderSet.Id,
                    OrderType = itemDto.OrderType,
                    DrugId = itemDto.DrugId,
                    ServiceId = itemDto.ServiceId,
                    LabTestCode = itemDto.LabTestCode,
                    LabTestName = itemDto.LabTestName,
                    Instructions = itemDto.Instructions,
                    SortOrder = itemDto.SortOrder,
                    IsRequired = itemDto.IsRequired,
                    Priority = itemDto.Priority,
                    DefaultStartDateOffset = itemDto.DefaultStartDateOffset,
                    DefaultDurationDays = itemDto.DefaultDurationDays,
                    MedicationDetails = itemDto.MedicationDetails,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                orderSet.Items.Add(item);
            }
        }

        orderSet.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("OrderSet {OrderSetId} updated by User {UserId}", id, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Update",
            entityType: nameof(OrderSet),
            entityId: orderSet.Id.ToString(),
            description: $"Updated OrderSet: {orderSet.Name}",
            cancellationToken: cancellationToken);

        return _mapper.Map<OrderSetDto>(orderSet);
    }

    public async Task<bool> DeleteOrderSetAsync(Guid id, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var orderSet = await _context.OrderSets
            .FirstOrDefaultAsync(os => os.Id == id && !os.IsDeleted, cancellationToken);

        if (orderSet == null)
            throw new KeyNotFoundException($"OrderSet with ID {id} not found");

        // Проверка прав доступа
        if (!orderSet.IsGlobal && orderSet.CreatedByStaffId != currentUserId)
            throw new UnauthorizedAccessException("You don't have permission to delete this OrderSet");

        orderSet.IsDeleted = true;
        orderSet.DeletedAt = DateTime.UtcNow;
        orderSet.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("OrderSet {OrderSetId} deleted by User {UserId}", id, currentUserId);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "Delete",
            entityType: nameof(OrderSet),
            entityId: orderSet.Id.ToString(),
            description: $"Deleted OrderSet: {orderSet.Name}",
            cancellationToken: cancellationToken);

        return true;
    }

    /// <summary>
    /// ⭐ КЛЮЧЕВОЙ МЕТОД: Применить набор назначений к Encounter
    /// </summary>
    public async Task<List<ClinicalOrderDto>> ApplyOrderSetAsync(
        Guid orderSetId,
        Guid encounterId,
        Guid currentUserId,
        ApplyOrderSetOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        // Загружаем набор
        var orderSet = await _context.OrderSets
            .Include(os => os.Items.Where(i => !i.IsDeleted))
                .ThenInclude(item => item.Drug)
            .Include(os => os.Items)
                .ThenInclude(item => item.Service)
            .FirstOrDefaultAsync(os => os.Id == orderSetId && !os.IsDeleted, cancellationToken);

        if (orderSet == null)
            throw new KeyNotFoundException($"OrderSet {orderSetId} not found");

        // Проверяем Encounter
        var encounter = await _context.Encounters
            .FirstOrDefaultAsync(e => e.Id == encounterId && !e.IsDeleted, cancellationToken);

        if (encounter == null)
            throw new KeyNotFoundException($"Encounter {encounterId} not found");

        if (encounter.Status == EncounterStatus.Signed)
            throw new InvalidOperationException("Cannot apply order set to signed encounter");

        var createdOrders = new List<ClinicalOrderDto>();
        var defaultStartDate = options?.StartDate ?? DateTime.UtcNow;
        var excludedItemIds = options?.ExcludedItemIds ?? new List<Guid>();

        // Создаем назначения для каждого элемента набора
        foreach (var item in orderSet.Items.OrderBy(i => i.SortOrder))
        {
            // Пропускаем необязательные элементы, если они отмечены для исключения
            if (!item.IsRequired && excludedItemIds.Contains(item.Id))
            {
                _logger.LogInformation(
                    "Skipping excluded OrderSetItem {ItemId} from OrderSet {OrderSetId}",
                    item.Id, orderSetId);
                continue;
            }

            try
            {
                // Вычисляем дату начала на основе DefaultStartDateOffset
                var startDate = CalculateStartDate(item.DefaultStartDateOffset, defaultStartDate);
                DateTime? endDate = item.DefaultDurationDays.HasValue
                    ? (DateTime?)startDate.AddDays(item.DefaultDurationDays.Value)
                    : null;

                var createOrderDto = new CreateClinicalOrderDto
                {
                    EncounterId = encounterId,
                    StaffId = currentUserId,
                    Type = item.OrderType,
                    DrugId = item.DrugId,
                    ServiceId = item.ServiceId,
                    LabTestCode = item.LabTestCode,
                    LabTestName = item.LabTestName,
                    Instructions = item.Instructions ?? string.Empty,
                    Priority = item.Priority,
                    StartDate = startDate,
                    EndDate = endDate,
                    MedicationDetails = item.MedicationDetails,
                    AutoCreateExecutions = true, // Автоматически создаем выполнения для назначений
                };

                var order = await _orderService.CreateAsync(createOrderDto, currentUserId, cancellationToken);
                createdOrders.Add(order);

                _logger.LogInformation(
                    "Created order {OrderId} from OrderSetItem {ItemId} (OrderSet {OrderSetId})",
                    order.Id, item.Id, orderSetId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Failed to create order from OrderSetItem {ItemId} in OrderSet {OrderSetId}",
                    item.Id, orderSetId);
                // Продолжаем создание остальных назначений даже при ошибке
            }
        }

        // Обновляем статистику использования
        orderSet.UsageCount++;
        orderSet.LastUsedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Applied OrderSet {OrderSetId} to Encounter {EncounterId}. Created {Count} orders.",
            orderSetId, encounterId, createdOrders.Count);

        // Аудит
        await _auditService.LogActionAsync(
            userId: currentUserId.ToString(),
            action: "ApplyOrderSet",
            entityType: nameof(OrderSet),
            entityId: orderSet.Id.ToString(),
            description: $"Applied OrderSet '{orderSet.Name}' to Encounter {encounterId}. Created {createdOrders.Count} orders.",
            cancellationToken: cancellationToken);

        return createdOrders;
    }

    /// <summary>
    /// Вычисляет дату начала на основе относительного смещения
    /// </summary>
    private DateTime CalculateStartDate(string? defaultStartDateOffset, DateTime baseDate)
    {
        if (string.IsNullOrEmpty(defaultStartDateOffset))
            return baseDate;

        // Парсим относительные значения: "Now", "+1 day", "+2 hours", "+30 minutes"
        var offset = defaultStartDateOffset.Trim().ToLower();

        if (offset == "now" || offset == "0")
            return baseDate;

        try
        {
            // Формат: "+N unit" где unit = day, hour, minute
            if (offset.StartsWith("+"))
            {
                var parts = offset.Substring(1).Trim().Split(' ');
                if (parts.Length >= 2 && int.TryParse(parts[0], out var value))
                {
                    var unit = parts[1].ToLower();
                    return unit switch
                    {
                        "day" or "days" => baseDate.AddDays(value),
                        "hour" or "hours" => baseDate.AddHours(value),
                        "minute" or "minutes" => baseDate.AddMinutes(value),
                        _ => baseDate
                    };
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse DefaultStartDateOffset: {Offset}. Using baseDate.", defaultStartDateOffset);
        }

        return baseDate;
    }
}

