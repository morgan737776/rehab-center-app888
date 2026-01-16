using System.ComponentModel.DataAnnotations;
using RehabCenter.Core.Enums;

namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для набора назначений (Order Set)
/// ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
/// </summary>
public class OrderSetDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Category { get; set; }
    public string? SuggestedICD10Code { get; set; }
    public bool IsGlobal { get; set; }
    public Guid? CreatedByStaffId { get; set; }
    public string? CreatedByStaffName { get; set; }
    public int UsageCount { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public List<OrderSetItemDto> Items { get; set; } = new();
    public int ItemsCount => Items.Count;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// DTO для элемента набора назначений
/// </summary>
public class OrderSetItemDto
{
    public Guid Id { get; set; }
    public Guid OrderSetId { get; set; }
    public OrderType OrderType { get; set; }
    public Guid? DrugId { get; set; }
    public string? DrugName { get; set; }
    public Guid? ServiceId { get; set; }
    public string? ServiceName { get; set; }
    public string? LabTestCode { get; set; }
    public string? LabTestName { get; set; }
    public string? Instructions { get; set; }
    public int SortOrder { get; set; }
    public bool IsRequired { get; set; }
    public OrderPriority Priority { get; set; }
    public string? DefaultStartDateOffset { get; set; }
    public int? DefaultDurationDays { get; set; }
    public string? MedicationDetails { get; set; }
}

/// <summary>
/// DTO для создания набора назначений
/// </summary>
public class CreateOrderSetDto
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    
    [MaxLength(1000)]
    public string? Description { get; set; }
    
    [MaxLength(50)]
    public string? Category { get; set; }
    
    [MaxLength(10)]
    public string? SuggestedICD10Code { get; set; }
    
    public bool IsGlobal { get; set; } = true;
    
    public List<CreateOrderSetItemDto> Items { get; set; } = new();
}

/// <summary>
/// DTO для создания элемента набора назначений
/// </summary>
public class CreateOrderSetItemDto
{
    [Required]
    public OrderType OrderType { get; set; }
    
    public Guid? DrugId { get; set; }
    public Guid? ServiceId { get; set; }
    public string? LabTestCode { get; set; }
    public string? LabTestName { get; set; }
    public string? Instructions { get; set; }
    public int SortOrder { get; set; } = 0;
    public bool IsRequired { get; set; } = true;
    public OrderPriority Priority { get; set; } = OrderPriority.Routine;
    public string? DefaultStartDateOffset { get; set; }
    public int? DefaultDurationDays { get; set; }
    public string? MedicationDetails { get; set; }
}

/// <summary>
/// DTO для обновления набора назначений
/// </summary>
public class UpdateOrderSetDto
{
    [MaxLength(200)]
    public string? Name { get; set; }
    
    [MaxLength(1000)]
    public string? Description { get; set; }
    
    [MaxLength(50)]
    public string? Category { get; set; }
    
    [MaxLength(10)]
    public string? SuggestedICD10Code { get; set; }
    
    public bool? IsGlobal { get; set; }
    
    public List<CreateOrderSetItemDto>? Items { get; set; }
}

/// <summary>
/// DTO для применения набора назначений
/// </summary>
public class ApplyOrderSetDto
{
    [Required]
    public Guid EncounterId { get; set; }
    
    public DateTime? StartDate { get; set; }
    
    public List<Guid>? ExcludedItemIds { get; set; }
}

