using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace RehabCenter.Core.Entities;

/// <summary>
/// Согласие пациента на обработку персональных данных (152-ФЗ, GDPR)
/// МОДУЛЬ 5: Гранулярное управление согласиями
/// </summary>
public class PatientConsent : BaseEntity
{
    /// <summary>
    /// ID пациента
    /// </summary>
    [Required]
    public Guid PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    /// <summary>
    /// Тип согласия (ConsentType enum)
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ConsentType { get; set; } = string.Empty; // MedicalTreatment, DataProcessing, Research, Marketing, etc.

    /// <summary>
    /// Scope согласия (JSONB) - детализация разрешенных действий
    /// Пример: {"read": true, "write": false, "share": ["EMK", "Insurance"], "export": false}
    /// </summary>
    [Required]
    [Column(TypeName = "jsonb")]
    public string Scope { get; set; } = "{}";

    /// <summary>
    /// Дата предоставления согласия
    /// </summary>
    [Required]
    public DateTime ConsentDate { get; set; }

    /// <summary>
    /// Дата истечения согласия (null = бессрочное)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }

    /// <summary>
    /// Активно ли согласие
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Дата отзыва согласия
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// Причина отзыва согласия
    /// </summary>
    [MaxLength(1000)]
    public string? RevocationReason { get; set; }

    /// <summary>
    /// Способ предоставления согласия (Electronic, Paper, Verbal, etc.)
    /// </summary>
    [MaxLength(50)]
    public string? ConsentMethod { get; set; }

    /// <summary>
    /// IP адрес, с которого было предоставлено согласие
    /// </summary>
    [MaxLength(50)]
    public string? IpAddress { get; set; }

    /// <summary>
    /// User Agent браузера
    /// </summary>
    [MaxLength(500)]
    public string? UserAgent { get; set; }

    /// <summary>
    /// Подпись пациента (если требуется)
    /// </summary>
    [Column(TypeName = "text")]
    public string? DigitalSignature { get; set; }

    /// <summary>
    /// Версия документа согласия
    /// </summary>
    [MaxLength(50)]
    public string? ConsentDocumentVersion { get; set; }

    /// <summary>
    /// Дополнительная информация (JSONB)
    /// </summary>
    [Column(TypeName = "jsonb")]
    public string? Metadata { get; set; }
}

/// <summary>
/// Типы согласий
/// </summary>
public static class ConsentTypes
{
    public const string MedicalTreatment = "MedicalTreatment"; // Согласие на медицинское вмешательство
    public const string DataProcessing = "DataProcessing"; // Согласие на обработку персональных данных
    public const string DataSharing = "DataSharing"; // Согласие на передачу данных третьим лицам
    public const string Research = "Research"; // Согласие на участие в исследованиях
    public const string Marketing = "Marketing"; // Согласие на маркетинговые коммуникации
    public const string EMKIntegration = "EMKIntegration"; // Согласие на интеграцию с ЭМК
    public const string Insurance = "Insurance"; // Согласие на передачу данных страховой компании
}

/// <summary>
/// Scope действия для согласий
/// </summary>
public static class ConsentScopes
{
    public const string Read = "read"; // Чтение данных
    public const string Write = "write"; // Запись данных
    public const string Update = "update"; // Обновление данных
    public const string Delete = "delete"; // Удаление данных
    public const string Share = "share"; // Передача данных
    public const string Export = "export"; // Экспорт данных
    public const string Archive = "archive"; // Архивирование данных
}





