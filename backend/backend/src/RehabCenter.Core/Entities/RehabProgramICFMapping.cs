namespace RehabCenter.Core.Entities;

/// <summary>
/// Связь между программой реабилитации и МКФ кодом
/// Используется для автоматического подбора программ на основе МКФ оценок
/// </summary>
public class RehabProgramICFMapping : BaseEntity
{
    public Guid RehabProgramId { get; set; }
    public RehabProgram RehabProgram { get; set; } = null!;

    public Guid ICFCodeId { get; set; }
    public ICFCode ICFCode { get; set; } = null!;

    /// <summary>
    /// Минимальная оценка по МКФ для данного кода (0-4)
    /// </summary>
    public int? MinScore { get; set; }

    /// <summary>
    /// Максимальная оценка по МКФ для данного кода (0-4)
    /// </summary>
    public int? MaxScore { get; set; }

    /// <summary>
    /// Является ли данный МКФ код обязательным для программы
    /// </summary>
    public bool IsRequired { get; set; } = false;

    /// <summary>
    /// Приоритет соответствия (для ранжирования программ)
    /// </summary>
    public int Priority { get; set; } = 0;

    /// <summary>
    /// Описание связи (например, "Программа показана при ограничениях в передвижении")
    /// </summary>
    public string? Description { get; set; }
}

