using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Тикет для разрешения конфликтов данных пациентов (MDM)
/// </summary>
public class DataConflictTicket : BaseEntity
{
    /// <summary>
    /// ID основного пациента
    /// </summary>
    [Required]
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    /// <summary>
    /// ID конфликтующего пациента
    /// </summary>
    [Required]
    public Guid ConflictingPatientId { get; set; }
    public Patient ConflictingPatient { get; set; } = null!;

    /// <summary>
    /// Тип конфликта (Duplicate, DataMismatch, etc.)
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ConflictType { get; set; } = string.Empty;

    /// <summary>
    /// Конфликтующие поля (JSONB)
    /// </summary>
    [Required]
    [Column(TypeName = "jsonb")]
    public string ConflictingFields { get; set; } = "{}";

    /// <summary>
    /// Статус (Pending, Resolved, Merged)
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "Pending";

    /// <summary>
    /// Стратегия разрешения (ExternalWins, Manual, SmartMerge)
    /// </summary>
    [MaxLength(50)]
    public string? ResolutionStrategy { get; set; }

    /// <summary>
    /// Кто разрешил конфликт
    /// </summary>
    public Guid? ResolvedBy { get; set; }

    /// <summary>
    /// Когда разрешен конфликт
    /// </summary>
    public DateTime? ResolvedAt { get; set; }

    /// <summary>
    /// Заметки о разрешении
    /// </summary>
    [Column(TypeName = "text")]
    public string? ResolutionNotes { get; set; }
}







