namespace RehabCenter.Core.Entities;

/// <summary>
/// Технические средства реабилитации (ТСР) пациента
/// </summary>
public class PatientTSR : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    /// <summary>
    /// Наименование ТСР
    /// </summary>
    public string Name { get; set; } = string.Empty; // Инвалидная коляска, костыли, протез и т.д.
    
    /// <summary>
    /// Тип ТСР
    /// </summary>
    public string Type { get; set; } = string.Empty; // Коляска, протез, слуховой аппарат и т.д.
    
    /// <summary>
    /// Дата получения
    /// </summary>
    public DateTime? ReceivedDate { get; set; }
    
    /// <summary>
    /// Срок действия (если есть)
    /// </summary>
    public DateTime? ExpiryDate { get; set; }
    
    /// <summary>
    /// Серийный номер/инвентарный номер
    /// </summary>
    public string? SerialNumber { get; set; }
    
    /// <summary>
    /// Производитель
    /// </summary>
    public string? Manufacturer { get; set; }
    
    /// <summary>
    /// Состояние (исправен, требует ремонта, требует замены)
    /// </summary>
    public string Status { get; set; } = "Исправен";
    
    /// <summary>
    /// Необходимость замены/ремонта
    /// </summary>
    public bool NeedsReplacement { get; set; }
    
    /// <summary>
    /// Дата последнего обслуживания
    /// </summary>
    public DateTime? LastServiceDate { get; set; }
    
    /// <summary>
    /// Примечания
    /// </summary>
    public string? Notes { get; set; }
}



