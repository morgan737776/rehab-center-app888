using System.ComponentModel.DataAnnotations;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// План реабилитации - структурированное расширение RehabilitationCourse
/// Связь: один к одному с RehabilitationCourse (опционально)
/// </summary>
public class RehabPlan : BaseEntity
{
    // Связь с курсом реабилитации (ОСНОВНАЯ СВЯЗЬ)
    [Required]
    public Guid RehabilitationCourseId { get; set; }
    public RehabilitationCourse RehabilitationCourse { get; set; } = null!;
    
    // Связь со случаем обслуживания (для контекста)
    public Guid? EncounterId { get; set; }
    public Clinical.Encounter? Encounter { get; set; }
    
    // Врач, создавший план
    [Required]
    public Guid CreatedByStaffId { get; set; }
    public Staff CreatedByStaff { get; set; } = null!;
    
    // Даты (дублируются из RehabilitationCourse, но могут быть уточнены)
    [Required]
    public DateTime StartDate { get; set; }
    
    public DateTime? PlannedEndDate { get; set; }
    
    public DateTime? EndDate { get; set; }
    
    // Статус плана (синхронизируется с CourseStatus)
    [Required]
    public RehabPlanStatus Status { get; set; } = RehabPlanStatus.Active;
    
    // Прогноз (текст)
    [MaxLength(2000)]
    public string? Prognosis { get; set; }
    
    // Эффективность (% достижения целей) - рассчитывается при закрытии
    [Range(0, 100)]
    public decimal? EffectivenessPercentage { get; set; }
    
    // Цели реабилитации
    public ICollection<RehabGoal> Goals { get; set; } = new List<RehabGoal>();
}



