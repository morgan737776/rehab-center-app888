using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Запись об экстренном доступе (Break-glass Access)
/// Используется для отслеживания случаев, когда пользователь получил доступ
/// к ресурсу, к которому у него нет обычных прав доступа
/// </summary>
public class BreakGlassAccess : BaseEntity
{
    /// <summary>
    /// Пользователь, запросивший доступ
    /// </summary>
    [Required]
    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    /// <summary>
    /// ID ресурса, к которому предоставлен доступ (например, PatientId)
    /// </summary>
    [Required]
    public Guid ResourceId { get; set; }

    /// <summary>
    /// Тип ресурса (Patient, Document, Encounter и т.д.)
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ResourceType { get; set; } = string.Empty;

    /// <summary>
    /// Причина доступа (обязательное поле)
    /// </summary>
    [Required]
    [MaxLength(1000)]
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Токен доступа (для временного доступа)
    /// </summary>
    [Required]
    [MaxLength(512)]
    public string AccessToken { get; set; } = string.Empty;

    /// <summary>
    /// Время начала доступа
    /// </summary>
    [Required]
    public DateTime StartTime { get; set; }

    /// <summary>
    /// Время окончания доступа
    /// </summary>
    [Required]
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// Активен ли доступ
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Время отзыва доступа (если был отозван досрочно)
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// Пользователь, отозвавший доступ
    /// </summary>
    public Guid? RevokedByUserId { get; set; }
    public ApplicationUser? RevokedByUser { get; set; }

    /// <summary>
    /// Причина отзыва доступа
    /// </summary>
    [MaxLength(500)]
    public string? RevocationReason { get; set; }

    /// <summary>
    /// IP адрес, с которого был запрошен доступ
    /// </summary>
    [MaxLength(50)]
    public string? IpAddress { get; set; }

    /// <summary>
    /// User Agent браузера
    /// </summary>
    [MaxLength(500)]
    public string? UserAgent { get; set; }

    /// <summary>
    /// Дополнительная информация в формате JSON
    /// </summary>
    public string? MetadataJson { get; set; }
}

