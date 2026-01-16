namespace RehabCenter.Application.DTOs.Rehabilitation;

/// <summary>
/// Рекомендация программы реабилитации
/// </summary>
public class RehabProgramRecommendationDto
{
    public Guid ProgramId { get; set; }
    public string ProgramName { get; set; } = string.Empty;
    public string ProgramType { get; set; } = string.Empty;
    public string? Description { get; set; }
    
    /// <summary>
    /// Оценка релевантности (0-100)
    /// </summary>
    public int MatchScore { get; set; }
    
    /// <summary>
    /// Причина рекомендации
    /// </summary>
    public string MatchReason { get; set; } = string.Empty;
    
    /// <summary>
    /// Количество услуг в программе
    /// </summary>
    public int ServicesCount { get; set; }
    
    /// <summary>
    /// Соответствующие диагнозы
    /// </summary>
    public List<string> MatchingDiagnoses { get; set; } = new();
    
    /// <summary>
    /// Соответствующие МКФ коды
    /// </summary>
    public List<string> MatchingICFCodes { get; set; } = new();
}

