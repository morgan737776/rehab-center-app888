namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// Результат проверки взаимодействий лекарств
/// </summary>
public class DrugInteractionCheckResultDto
{
    /// <summary>
    /// Есть ли взаимодействия
    /// </summary>
    public bool HasInteractions { get; set; }
    
    /// <summary>
    /// Есть ли критические взаимодействия
    /// </summary>
    public bool HasCriticalInteractions { get; set; }
    
    /// <summary>
    /// Список взаимодействий
    /// </summary>
    public List<DrugInteractionDto> Interactions { get; set; } = new();
    
    /// <summary>
    /// Рекомендации
    /// </summary>
    public string? Recommendations { get; set; }
    
    /// <summary>
    /// Можно ли назначать вместе
    /// </summary>
    public bool CanPrescribeTogether { get; set; }
    
    /// <summary>
    /// Требуется ли мониторинг
    /// </summary>
    public bool RequiresMonitoring { get; set; }
}

/// <summary>
/// Информация о взаимодействии
/// </summary>
public class DrugInteractionDto
{
    public Guid Id { get; set; }
    public Guid Drug1Id { get; set; }
    public string Drug1Name { get; set; } = string.Empty;
    public Guid Drug2Id { get; set; }
    public string Drug2Name { get; set; } = string.Empty;
    public string SeverityLevel { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ClinicalSignificance { get; set; }
    public string? Recommendations { get; set; }
    public bool RequiresMonitoring { get; set; }
    public bool CanPrescribeTogether { get; set; }
}

/// <summary>
/// Рекомендация по назначению лекарства
/// </summary>
public class MedicationRecommendationDto
{
    public Guid DrugId { get; set; }
    public string DrugName { get; set; } = string.Empty;
    public bool IsSafeToPrescribe { get; set; }
    public List<DrugInteractionDto> Interactions { get; set; } = new();
    public string? Recommendation { get; set; }
    public List<string> Warnings { get; set; } = new();
}

