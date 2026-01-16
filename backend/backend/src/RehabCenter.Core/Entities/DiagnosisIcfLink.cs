using System.ComponentModel.DataAnnotations;
using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Справочник связей между диагнозами (ICD-10) и кодами МКФ
/// Используется для интеллектуальных подсказок при планировании реабилитации
/// </summary>
public class DiagnosisIcfLink : BaseEntity
{
    // Связь с кодом МКБ-10
    [Required]
    public Guid ICD10CodeId { get; set; }
    public ICD10Code ICD10Code { get; set; } = null!;
    
    // Связь с кодом МКФ
    [Required]
    public Guid ICFCodeId { get; set; }
    public ICFCode ICFCode { get; set; } = null!;
    
    // Сила связи (частота встречаемости)
    [Required]
    public LinkStrength Strength { get; set; } = LinkStrength.Medium;
    
    // Контекст применения (опционально)
    [MaxLength(500)]
    public string? ClinicalContext { get; set; }
    
    // Статистика использования (для ML в будущем)
    public int UsageCount { get; set; } = 0;
    
    public DateTime? LastUsedAt { get; set; }
}



