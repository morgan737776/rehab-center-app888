namespace RehabCenter.Application.DTOs.Clinical;

/// <summary>
/// Результат расчета балла по шкале
/// V4.0: Structured Data Capture
/// </summary>
public class ScaleScoreResult
{
    public int TotalScore { get; set; }
    public int? MaxScore { get; set; }
    public string? Interpretation { get; set; }
    public Dictionary<string, object> Details { get; set; } = new();
}







