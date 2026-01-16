namespace RehabCenter.Core.Entities;

/// <summary>
/// Код МКФ (Международная классификация функционирования, инвалидности и здоровья)
/// </summary>
public class ICFCode : BaseEntity
{
    public string Code { get; set; } = string.Empty; // b110, s730, d450, e115
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// Категория МКФ: "b" = функции, "s" = структуры, "d" = активность, "e" = факторы среды
    /// </summary>
    public string Category { get; set; } = string.Empty;
    
    /// <summary>
    /// Родительский код для иерархии (например, "b1" для "b110")
    /// </summary>
    public string? ParentCode { get; set; }
    
    /// <summary>
    /// Уровень в иерархии (1-5)
    /// </summary>
    public int Level { get; set; } = 1;
    
    /// <summary>
    /// Активен ли код в справочнике
    /// </summary>
    public bool IsActive { get; set; } = true;
}


