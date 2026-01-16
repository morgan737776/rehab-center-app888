using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Feature Flag для управления функциональностью системы
/// </summary>
public class FeatureFlag : BaseEntity
{
    /// <summary>
    /// Уникальное имя флага (например: "MobileRehabEnabled")
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Описание флага
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Включен ли флаг глобально
    /// </summary>
    public bool IsEnabled { get; set; } = false;

    /// <summary>
    /// Тип флага: Global, User, Region
    /// </summary>
    public Enums.FeatureFlagType Type { get; set; } = Enums.FeatureFlagType.Global;

    /// <summary>
    /// JSON конфигурация для условной логики (например: { "regions": ["Moscow"], "users": ["user-id"] })
    /// </summary>
    public string? Configuration { get; set; }

    /// <summary>
    /// Приоритет флага (для разрешения конфликтов)
    /// </summary>
    public int Priority { get; set; } = 0;

    /// <summary>
    /// Дата начала действия флага
    /// </summary>
    public DateTime? StartDate { get; set; }

    /// <summary>
    /// Дата окончания действия флага
    /// </summary>
    public DateTime? EndDate { get; set; }

    /// <summary>
    /// Процент пользователей для кого включен (0-100, для canary releases)
    /// </summary>
    public int? Percentage { get; set; }
}

