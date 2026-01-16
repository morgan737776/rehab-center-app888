using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для обновления плана реабилитации
/// </summary>
public class UpdateRehabPlanDto
{
    /// <summary>
    /// Дата начала плана
    /// </summary>
    public DateTime? StartDate { get; set; }
    
    /// <summary>
    /// Планируемая дата окончания
    /// </summary>
    public DateTime? PlannedEndDate { get; set; }
    
    /// <summary>
    /// Дата окончания
    /// </summary>
    public DateTime? EndDate { get; set; }
    
    /// <summary>
    /// Статус плана
    /// </summary>
    public Core.Enums.RehabPlanStatus? Status { get; set; }
    
    /// <summary>
    /// Прогноз (текст)
    /// </summary>
    [MaxLength(2000)]
    public string? Prognosis { get; set; }
}



