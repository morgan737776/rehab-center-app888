using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Заключение специалиста по процедуре
/// </summary>
public class ProcedureConclusion : BaseEntity
{
    /// <summary>
    /// Связь с назначением
    /// </summary>
    public Guid AppointmentId { get; set; }
    public Appointment Appointment { get; set; } = null!;
    
    /// <summary>
    /// Специалист, составивший заключение
    /// </summary>
    public Guid StaffId { get; set; }
    public Staff Staff { get; set; } = null!;
    
    /// <summary>
    /// Пациент
    /// </summary>
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    
    /// <summary>
    /// Тип заключения
    /// </summary>
    [MaxLength(100)]
    public string ConclusionType { get; set; } = string.Empty; // "Осмотр врача", "Заключение специалиста", "Рекомендации"
    
    /// <summary>
    /// Текст заключения
    /// </summary>
    public string ConclusionText { get; set; } = string.Empty;
    
    /// <summary>
    /// Жалобы пациента
    /// </summary>
    public string? PatientComplaints { get; set; }
    
    /// <summary>
    /// Объективные данные (осмотр)
    /// </summary>
    public string? ObjectiveData { get; set; }
    
    /// <summary>
    /// Рекомендации
    /// </summary>
    public string? Recommendations { get; set; }
    
    /// <summary>
    /// Дополнительные данные (JSON)
    /// </summary>
    public string? AdditionalDataJson { get; set; }
    
    /// <summary>
    /// Дата и время создания заключения
    /// </summary>
    public DateTime ConclusionDateTime { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Прикрепленные документы
    /// </summary>
    public ICollection<Document> Documents { get; set; } = new List<Document>();
}


