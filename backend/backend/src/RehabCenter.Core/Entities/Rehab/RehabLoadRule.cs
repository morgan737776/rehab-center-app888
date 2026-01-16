using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Core.Entities.Rehab;

/// <summary>
/// Правило нагрузки для реабилитации
/// ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)
/// </summary>
public class RehabLoadRule : BaseEntity
{
    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty; // "Максимальная нагрузка ШРМ 5"
    
    [MaxLength(500)]
    public string? Description { get; set; }
    
    // Условия применения
    public int? MaxShrmScore { get; set; } // Применяется если ШРМ <= этого значения
    public int? MinShrmScore { get; set; }
    
    [MaxLength(10)]
    public string? ICD10Code { get; set; } // Применяется для конкретного диагноза
    
    // Правила нагрузки
    public int MaxHoursPerDay { get; set; } = 8; // Максимум часов процедур в день
    public int MaxConsecutiveHours { get; set; } = 3; // Максимум часов подряд без перерыва
    public int MinBreakMinutes { get; set; } = 30; // Минимальный перерыв между процедурами (минуты)
    
    // Ограничения по типам процедур
    public int? MaxPhysiotherapyHours { get; set; } // Максимум часов ЛФК в день
    public int? MaxMassageHours { get; set; } // Максимум часов массажа в день
    public int? MaxOccupationalTherapyHours { get; set; } // Максимум часов эрготерапии в день
    
    // Активность
    public bool IsActive { get; set; } = true;
    public int Priority { get; set; } = 0; // Приоритет правила (выше = применяется первым)
}

