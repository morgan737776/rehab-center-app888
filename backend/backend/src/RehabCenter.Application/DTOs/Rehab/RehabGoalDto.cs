namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для цели реабилитации
/// </summary>
public class RehabGoalDto
{
    public Guid Id { get; set; }
    public Guid RehabPlanId { get; set; }
    public Guid ICFCodeId { get; set; }
    public string ICFCode { get; set; } = string.Empty;
    public string ICFDescription { get; set; } = string.Empty;
    public string ICFCategory { get; set; } = string.Empty;
    public Core.Enums.GoalType Type { get; set; }
    public int InitialValue { get; set; }
    public int TargetValue { get; set; }
    public int? CurrentValue { get; set; }
    public DateTime? Deadline { get; set; }
    public string? Description { get; set; }
    public bool IsAchieved { get; set; }
    public DateTime? AchievedDate { get; set; }
    public Guid? ProgressMetricId { get; set; }
    public Guid? SocialRequestId { get; set; }
    
    // SMART критерии
    public string? SmartSpecific { get; set; }
    public string? SmartMeasurable { get; set; }
    public string? SmartAchievable { get; set; }
    public string? SmartRelevant { get; set; }
    public string? SmartTimeBound { get; set; }
    
    // Домен МКФ
    public string? IcfDomain { get; set; }
    
    // Ответственный
    public Guid? ResponsibleStaffId { get; set; }
    public string? ResponsibleStaffName { get; set; }
    
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}



