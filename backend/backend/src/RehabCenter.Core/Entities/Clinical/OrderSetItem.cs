using System.ComponentModel.DataAnnotations;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Элемент набора назначений
/// ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
/// </summary>
public class OrderSetItem : BaseEntity
{
    [Required]
    public Guid OrderSetId { get; set; }
    public OrderSet OrderSet { get; set; } = null!;
    
    // Тип назначения
    [Required]
    public OrderType OrderType { get; set; }
    
    // Данные назначения
    public Guid? DrugId { get; set; }
    public Drug? Drug { get; set; }
    
    public Guid? ServiceId { get; set; }
    public Service? Service { get; set; }
    
    [MaxLength(100)]
    public string? LabTestCode { get; set; }
    
    [MaxLength(200)]
    public string? LabTestName { get; set; }
    
    [MaxLength(500)]
    public string? Instructions { get; set; }
    
    // Порядок в наборе
    [Required]
    public int SortOrder { get; set; } = 0;
    
    // Обязательность (можно ли отменить при применении набора)
    public bool IsRequired { get; set; } = true;
    
    // Значения по умолчанию
    public OrderPriority Priority { get; set; } = OrderPriority.Routine;
    
    // Относительное время начала (например, "Now", "+1 day", "+2 hours")
    // Хранится как строка для гибкости, парсится при применении
    [MaxLength(50)]
    public string? DefaultStartDateOffset { get; set; } // "Now", "+1 day", "+2 hours"
    
    // Длительность в днях (для лекарств)
    public int? DefaultDurationDays { get; set; }
    
    // Детали медикамента (JSON, если нужны специфические дозировки)
    [MaxLength(1000)]
    public string? MedicationDetails { get; set; } // JSON string
}

