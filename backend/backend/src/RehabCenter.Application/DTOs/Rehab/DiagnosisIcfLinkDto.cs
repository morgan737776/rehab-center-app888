namespace RehabCenter.Application.DTOs.Rehab;

/// <summary>
/// DTO для связи диагноза с МКФ кодом
/// </summary>
public class DiagnosisIcfLinkDto
{
    public Guid Id { get; set; }
    public Guid ICD10CodeId { get; set; }
    public string ICD10Code { get; set; } = string.Empty;
    public string ICD10Description { get; set; } = string.Empty;
    public Guid ICFCodeId { get; set; }
    public string ICFCode { get; set; } = string.Empty;
    public string ICFDescription { get; set; } = string.Empty;
    public string ICFCategory { get; set; } = string.Empty;
    public Core.Enums.LinkStrength Strength { get; set; }
    public string? ClinicalContext { get; set; }
    public int UsageCount { get; set; }
    public DateTime? LastUsedAt { get; set; }
}



