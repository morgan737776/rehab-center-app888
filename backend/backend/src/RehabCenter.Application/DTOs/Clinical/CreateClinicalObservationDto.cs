using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для создания клинического наблюдения
/// ⭐ РЕЖИМ ОБХОД (Ward Round Mode v4.1)
/// </summary>
public class CreateClinicalObservationDto
{
    [Required]
    public Guid EncounterId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Category { get; set; } = string.Empty; // Vitals, Lab, Exam, Scale

    [Required]
    [MaxLength(100)]
    public string Code { get; set; } = string.Empty; // BodyTemp, BloodPressure, HeartRate, etc.

    [MaxLength(200)]
    public string? DisplayName { get; set; }

    [Required]
    public string Value { get; set; } = "{}"; // JSON string

    [Required]
    public DateTime EffectiveDateTime { get; set; }

    [MaxLength(50)]
    public string Status { get; set; } = "final";

    [MaxLength(50)]
    public string? Interpretation { get; set; }

    public string? ReferenceRange { get; set; } // JSON string

    public string? Metadata { get; set; } // JSON string
}

