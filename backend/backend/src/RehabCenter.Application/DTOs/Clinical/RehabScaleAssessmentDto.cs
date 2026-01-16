namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// DTO для оценки по шкале реабилитации
/// V4.0: Structured Data Capture
/// </summary>
public class RehabScaleAssessmentDto
{
    public Guid Id { get; set; }
    public Guid EncounterId { get; set; }
    public string ScaleType { get; set; } = string.Empty;
    public int TotalScore { get; set; }
    public int? MaxScore { get; set; }
    public Dictionary<string, object> Details { get; set; } = new();
    public string? Interpretation { get; set; }
    public DateTime AssessmentDate { get; set; }
    public Guid AssessorId { get; set; }
    public string? AssessorName { get; set; }
    public string? Comments { get; set; }
    public Guid? PreviousAssessmentId { get; set; }
    public int? ScoreChange { get; set; }
    public DateTime CreatedAt { get; set; }
}







