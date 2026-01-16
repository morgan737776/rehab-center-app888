namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для клинического наблюдения
/// V4.0: Structured Data Capture
/// </summary>
public class ClinicalObservationDto
{
    public Guid Id { get; set; }
    public Guid EncounterId { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public object Value { get; set; } = new();
    public DateTime EffectiveDateTime { get; set; }
    public Guid PerformerId { get; set; }
    public string? PerformerName { get; set; }
    public string Status { get; set; } = "final";
    public string? Interpretation { get; set; }
    public object? ReferenceRange { get; set; }
    public DateTime CreatedAt { get; set; }
}







