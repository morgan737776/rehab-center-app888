using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для создания плана реабилитации
/// </summary>
public class CreateRehabPlanDto
{
    /// <summary>
    /// ID курса реабилитации (обязательно)
    /// </summary>
    [Required]
    public Guid RehabilitationCourseId { get; set; }
    
    /// <summary>
    /// ID случая обслуживания (опционально)
    /// </summary>
    public Guid? EncounterId { get; set; }
    
    /// <summary>
    /// Дата начала плана
    /// </summary>
    [Required]
    public DateTime StartDate { get; set; }
    
    /// <summary>
    /// Планируемая дата окончания
    /// </summary>
    public DateTime? PlannedEndDate { get; set; }
    
    /// <summary>
    /// Прогноз (текст)
    /// </summary>
    [MaxLength(2000)]
    public string? Prognosis { get; set; }
}



