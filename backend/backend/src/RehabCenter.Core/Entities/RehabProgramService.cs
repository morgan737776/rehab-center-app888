namespace RehabCenter.Core.Entities;

/// <summary>
/// Связь между программой реабилитации и услугой,
/// описывающая, какие услуги входят в программу и с какими параметрами.
/// </summary>
public class RehabProgramService : BaseEntity
{
    public Guid RehabProgramId { get; set; }
    public RehabProgram RehabProgram { get; set; } = null!;

    public Guid ServiceId { get; set; }
    public Service Service { get; set; } = null!;

    /// <summary>
    /// Является ли услуга обязательной для данной программы
    /// </summary>
    public bool IsRequired { get; set; } = false;

    /// <summary>
    /// Рекомендуемое количество процедур/сеансов
    /// </summary>
    public int? RecommendedCount { get; set; }

    /// <summary>
    /// Рекомендуемая частота (например, "Ежедневно", "2 раза в неделю", "1 раз в месяц")
    /// </summary>
    public string? RecommendedFrequency { get; set; }

    /// <summary>
    /// Рекомендуемая продолжительность в минутах (если отличается от стандартной)
    /// </summary>
    public int? RecommendedDuration { get; set; }

    /// <summary>
    /// Порядок выполнения услуги в рамках программы
    /// </summary>
    public int SequenceOrder { get; set; } = 0;

    /// <summary>
    /// Фаза реабилитации, на которой назначается услуга (например, "Острая", "Подострая", "Восстановительная", "Поддерживающая", "Все фазы")
    /// </summary>
    public string? Phase { get; set; }

    /// <summary>
    /// Показания для назначения данной услуги в рамках программы
    /// </summary>
    public string? Indications { get; set; }

    /// <summary>
    /// Противопоказания для назначения данной услуги в рамках программы
    /// </summary>
    public string? Contraindications { get; set; }

    /// <summary>
    /// Дополнительные примечания или особенности выполнения
    /// </summary>
    public string? Notes { get; set; }
}

