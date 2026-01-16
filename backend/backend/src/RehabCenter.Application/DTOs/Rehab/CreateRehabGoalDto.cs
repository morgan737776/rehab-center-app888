using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для создания цели реабилитации
/// </summary>
public class CreateRehabGoalDto
{
    /// <summary>
    /// ID кода МКФ (обязательно)
    /// </summary>
    [Required]
    public Guid ICFCodeId { get; set; }
    
    /// <summary>
    /// Тип цели
    /// </summary>
    [Required]
    public Core.Enums.GoalType Type { get; set; }
    
    /// <summary>
    /// Начальное значение (0-4)
    /// </summary>
    [Required]
    [Range(0, 4)]
    public int InitialValue { get; set; }
    
    /// <summary>
    /// Целевое значение (0-4)
    /// </summary>
    [Required]
    [Range(0, 4)]
    public int TargetValue { get; set; }
    
    /// <summary>
    /// Срок достижения цели
    /// </summary>
    public DateTime? Deadline { get; set; }
    
    /// <summary>
    /// Описание цели
    /// </summary>
    [MaxLength(1000)]
    public string? Description { get; set; }
    
    /// <summary>
    /// ID метрики прогресса (опционально)
    /// </summary>
    public Guid? ProgressMetricId { get; set; }
    
    // SMART критерии
    public string? SmartSpecific { get; set; }
    public string? SmartMeasurable { get; set; }
    public string? SmartAchievable { get; set; }
    public string? SmartRelevant { get; set; }
    public string? SmartTimeBound { get; set; }
    
    // Ответственный
    public Guid? ResponsibleStaffId { get; set; }
}



