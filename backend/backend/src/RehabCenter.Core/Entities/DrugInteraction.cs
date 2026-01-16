namespace RehabCenter.Core.Entities;

/// <summary>
/// Взаимодействие между лекарственными препаратами
/// </summary>
public class DrugInteraction : BaseEntity
{
    public Guid Drug1Id { get; set; }
    public Drug Drug1 { get; set; } = null!;

    public Guid Drug2Id { get; set; }
    public Drug Drug2 { get; set; } = null!;

    /// <summary>
    /// Тип взаимодействия: Critical, Major, Moderate, Minor
    /// </summary>
    public string InteractionType { get; set; } = string.Empty;

    /// <summary>
    /// Уровень опасности: Critical (критический), Major (серьезный), Moderate (умеренный), Minor (незначительный)
    /// </summary>
    public string SeverityLevel { get; set; } = "Moderate";

    /// <summary>
    /// Описание взаимодействия
    /// </summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Клинические последствия взаимодействия
    /// </summary>
    public string? ClinicalSignificance { get; set; }

    /// <summary>
    /// Рекомендации по предотвращению или минимизации взаимодействия
    /// </summary>
    public string? Recommendations { get; set; }

    /// <summary>
    /// Требуется ли мониторинг при одновременном приеме
    /// </summary>
    public bool RequiresMonitoring { get; set; }

    /// <summary>
    /// Можно ли принимать вместе при корректировке дозировки
    /// </summary>
    public bool CanBeTakenTogetherWithAdjustment { get; set; }

    /// <summary>
    /// Источник информации о взаимодействии
    /// </summary>
    public string? Source { get; set; } // FDA, EMA, Micromedex, Drugs.com и т.д.

    /// <summary>
    /// Дата последнего обновления информации
    /// </summary>
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}





