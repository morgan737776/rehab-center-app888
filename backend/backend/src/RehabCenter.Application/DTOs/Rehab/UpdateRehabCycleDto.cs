using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для обновления эпизода реабилитации
/// </summary>
public class UpdateRehabCycleDto
{
    [Range(0, 6)]
    public int? ShrmScore { get; set; }
    
    public DateTime? ShrmAssessmentDate { get; set; }
    
    public string? IcfProfile { get; set; } // JSON string
    
    public DateTime? IcfProfileDate { get; set; }
    
    public DateTime? EndDate { get; set; }
    
    public Core.Enums.RehabCycleStatus? Status { get; set; }
    
    public string? Notes { get; set; }
}

