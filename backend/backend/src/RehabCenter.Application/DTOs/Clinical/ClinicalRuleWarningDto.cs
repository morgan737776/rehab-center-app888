namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для предупреждения от системы контроля качества (Clinical Rules)
/// </summary>
public class ClinicalRuleWarningDto
{
    /// <summary>
    /// Код правила, которое сработало
    /// </summary>
    public string RuleCode { get; set; } = string.Empty;

    /// <summary>
    /// Название правила
    /// </summary>
    public string RuleName { get; set; } = string.Empty;

    /// <summary>
    /// Уровень серьезности (Warning, Error, Info)
    /// </summary>
    public string Severity { get; set; } = "Warning";

    /// <summary>
    /// Сообщение для врача
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Рекомендация по исправлению
    /// </summary>
    public string? Recommendation { get; set; }
}

