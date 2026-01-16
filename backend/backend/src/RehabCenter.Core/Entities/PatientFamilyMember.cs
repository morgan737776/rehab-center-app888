using RehabCenter.Core.Enums;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Член семьи пациента
/// </summary>
public class PatientFamilyMember : BaseEntity
{
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    /// <summary>
    /// ФИО члена семьи
    /// </summary>
    public string FullName { get; set; } = string.Empty;
    
    /// <summary>
    /// Степень родства
    /// </summary>
    public string Relation { get; set; } = string.Empty; // Мать, отец, супруг, сын, дочь и т.д.
    
    /// <summary>
    /// Дата рождения
    /// </summary>
    public DateTime? DateOfBirth { get; set; }
    
    /// <summary>
    /// Телефон
    /// </summary>
    public string? Phone { get; set; }
    
    /// <summary>
    /// Email
    /// </summary>
    public string? Email { get; set; }
    
    /// <summary>
    /// Адрес проживания
    /// </summary>
    public string? Address { get; set; }
    
    /// <summary>
    /// Приоритет контакта
    /// </summary>
    public ContactPriority Priority { get; set; } = ContactPriority.Secondary;
    
    /// <summary>
    /// Состояние здоровья (если есть проблемы)
    /// </summary>
    public string? HealthStatus { get; set; }
    
    /// <summary>
    /// Примечания
    /// </summary>
    public string? Notes { get; set; }
}



