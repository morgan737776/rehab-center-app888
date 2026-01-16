using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Core.Entities.Clinical;

/// <summary>
/// Набор назначений (Order Set) - шаблон для быстрого создания группы назначений
/// ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
/// </summary>
public class OrderSet : BaseEntity
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty; // "Поступление: инсульт"
    
    [MaxLength(1000)]
    public string? Description { get; set; }
    
    // Категория (для группировки)
    [MaxLength(50)]
    public string? Category { get; set; } // "Emergency", "Rehabilitation", "Routine"
    
    // Связь с диагнозом (опционально) - для автопредложений
    [MaxLength(10)]
    public string? SuggestedICD10Code { get; set; } // "I63"
    
    // Кто может использовать (глобальный или личный)
    public bool IsGlobal { get; set; } = true;
    public Guid? CreatedByStaffId { get; set; }
    public Staff? CreatedByStaff { get; set; }
    
    // Элементы набора
    public ICollection<OrderSetItem> Items { get; set; } = new List<OrderSetItem>();
    
    // Статистика использования
    public int UsageCount { get; set; } = 0;
    public DateTime? LastUsedAt { get; set; }
}

