namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для подсказки МКФ кода
/// </summary>
public class IcfSuggestionDto
{
    public Guid ICFCodeId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public Core.Enums.LinkStrength Strength { get; set; }
    public string? ClinicalContext { get; set; }
    public int UsageCount { get; set; }
}



