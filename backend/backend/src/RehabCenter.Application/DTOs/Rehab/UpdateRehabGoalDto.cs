using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для обновления цели реабилитации
/// </summary>
public class UpdateRehabGoalDto
{
    /// <summary>
    /// Текущее значение (0-4)
    /// </summary>
    [Range(0, 4)]
    public int? CurrentValue { get; set; }
    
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
    /// Достигнута ли цель
    /// </summary>
    public bool? IsAchieved { get; set; }
    
    /// <summary>
    /// ID метрики прогресса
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



