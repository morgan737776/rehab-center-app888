using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для создания эпизода реабилитации
/// </summary>
public class CreateRehabCycleDto
{
    [Required]
    public Guid RehabilitationCourseId { get; set; }
    
    [Required]
    public Guid PatientId { get; set; }
    
    public Guid? EncounterId { get; set; }
    
    [Range(0, 6)]
    public int? ShrmScore { get; set; }
    
    public string? IcfProfile { get; set; } // JSON string
    
    [Required]
    public DateTime StartDate { get; set; }
    
    public DateTime? EndDate { get; set; }
    
    public string? Notes { get; set; }
}

