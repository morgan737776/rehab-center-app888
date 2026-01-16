namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для правила нагрузки реабилитации
/// ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)
/// </summary>
public class RehabLoadRuleDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int? MaxShrmScore { get; set; }
    public int? MinShrmScore { get; set; }
    public string? ICD10Code { get; set; }
    public int MaxHoursPerDay { get; set; }
    public int MaxConsecutiveHours { get; set; }
    public int MinBreakMinutes { get; set; }
    public int? MaxPhysiotherapyHours { get; set; }
    public int? MaxMassageHours { get; set; }
    public int? MaxOccupationalTherapyHours { get; set; }
    public bool IsActive { get; set; }
    public int Priority { get; set; }
}

