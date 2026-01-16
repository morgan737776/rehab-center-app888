namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для плана реабилитации
/// </summary>
public class RehabPlanDto
{
    public Guid Id { get; set; }
    public Guid RehabilitationCourseId { get; set; }
    public Guid? EncounterId { get; set; }
    public Guid CreatedByStaffId { get; set; }
    public string CreatedByStaffName { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime? PlannedEndDate { get; set; }
    public DateTime? EndDate { get; set; }
    public Core.Enums.RehabPlanStatus Status { get; set; }
    public string? Prognosis { get; set; }
    public decimal? EffectivenessPercentage { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public List<RehabGoalDto> Goals { get; set; } = new();
}



