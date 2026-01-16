using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Умная фраза (Smart Phrase) - фразы-клише для быстрого ввода в клинических документах
/// Врач может создать свои фразы с коротким кодом, которые будут автоматически разворачиваться в полный текст
/// Пример: врач пишет ".norm" -> система подставляет "Живот мягкий, безболезненный. Перистальтика активная."
/// </summary>
public class SmartPhrase : BaseEntity
{
    /// <summary>
    /// ID пользователя (врача), которому принадлежит фраза
    /// Если null - фраза доступна всем (глобальная)
    /// </summary>
    public Guid? UserId { get; set; }
    public ApplicationUser? User { get; set; }

    /// <summary>
    /// Короткий код для вызова фразы (например, ".norm", ".abdomen", ".chest")
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ShortCode { get; set; } = string.Empty;

    /// <summary>
    /// Полный текст фразы, который будет подставлен
    /// </summary>
    [Required]
    [MaxLength(2000)]
    public string FullText { get; set; } = string.Empty;

    /// <summary>
    /// Категория фразы (для группировки в UI)
    /// Например: "PhysicalExam", "Assessment", "Plan", "Common"
    /// </summary>
    [MaxLength(50)]
    public string? Category { get; set; }

    /// <summary>
    /// Описание фразы (для подсказки в UI)
    /// </summary>
    [MaxLength(200)]
    public string? Description { get; set; }

    /// <summary>
    /// Является ли фраза глобальной (доступна всем пользователям)
    /// </summary>
    public bool IsGlobal { get; set; } = false;

    /// <summary>
    /// Количество использований (для статистики популярности)
    /// </summary>
    public int UsageCount { get; set; } = 0;

    /// <summary>
    /// Дата последнего использования
    /// </summary>
    public DateTime? LastUsedAt { get; set; }
}

