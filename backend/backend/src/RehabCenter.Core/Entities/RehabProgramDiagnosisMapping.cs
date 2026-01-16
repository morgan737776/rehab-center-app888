namespace RehabCenter.Core.Entities;

/// <summary>
/// Связь между программой реабилитации и диагнозом (ICD-10)
/// Используется для автоматического подбора программ на основе диагнозов
/// </summary>
public class RehabProgramDiagnosisMapping : BaseEntity
{
    public Guid RehabProgramId { get; set; }
    public RehabProgram RehabProgram { get; set; } = null!;

    /// <summary>
    /// Код МКБ-10 (может быть частичным, например "I6" для всех инсультов)
    /// </summary>
    public string ICD10Code { get; set; } = string.Empty;

    /// <summary>
    /// Тип связи с диагнозом
    /// </summary>
    public DiagnosisMappingType Type { get; set; } = DiagnosisMappingType.Primary;

    /// <summary>
    /// Приоритет соответствия (для ранжирования программ)
    /// </summary>
    public int Priority { get; set; } = 0;

    /// <summary>
    /// Описание связи (например, "Программа показана при инсультах")
    /// </summary>
    public string? Description { get; set; }
}

/// <summary>
/// Тип связи диагноза с программой
/// </summary>
public enum DiagnosisMappingType
{
    /// <summary>
    /// Основной диагноз - программа показана при этом диагнозе
    /// </summary>
    Primary = 0,

    /// <summary>
    /// Сопутствующий диагноз - программа может быть полезна при этом диагнозе
    /// </summary>
    Secondary = 1,

    /// <summary>
    /// Противопоказание - программа НЕ показана при этом диагнозе
    /// </summary>
    Contraindication = 2
}

