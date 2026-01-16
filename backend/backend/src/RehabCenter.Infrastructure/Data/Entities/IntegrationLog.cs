using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Entities;

/// <summary>
/// Лог интеграции с внешними системами (ЭМК, ЕГИСЗ, ЕМИАС)
/// Для детального трекинга каждого запроса/ответа
/// </summary>
public class IntegrationLog : BaseEntity
{
    /// <summary>
    /// Тип интеграции (EMK, EGISZ, EMIAS)
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string IntegrationType { get; set; } = string.Empty;

    /// <summary>
    /// Направление (Inbound/Outbound)
    /// </summary>
    [Required]
    [MaxLength(20)]
    public string Direction { get; set; } = string.Empty; // "Inbound" или "Outbound"

    /// <summary>
    /// Операция (SearchPatient, SyncPatient, CreateEncounter, etc.)
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Operation { get; set; } = string.Empty;

    /// <summary>
    /// Статус запроса
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = string.Empty; // "Success", "Failed", "Pending", "Retrying"

    /// <summary>
    /// ID связанной сущности (PatientId, AppointmentId, EncounterId)
    /// </summary>
    public Guid? EntityId { get; set; }

    /// <summary>
    /// Тип сущности
    /// </summary>
    [MaxLength(50)]
    public string? EntityType { get; set; }

    /// <summary>
    /// Внешний ID (ExternalEMKId, etc.)
    /// </summary>
    [MaxLength(200)]
    public string? ExternalId { get; set; }

    /// <summary>
    /// URL запроса
    /// </summary>
    [MaxLength(500)]
    public string? RequestUrl { get; set; }

    /// <summary>
    /// HTTP метод
    /// </summary>
    [MaxLength(10)]
    public string? HttpMethod { get; set; }

    /// <summary>
    /// Тело запроса (JSON)
    /// </summary>
    [Column(TypeName = "jsonb")]
    public string? RequestBody { get; set; }

    /// <summary>
    /// Тело ответа (JSON)
    /// </summary>
    [Column(TypeName = "jsonb")]
    public string? ResponseBody { get; set; }

    /// <summary>
    /// HTTP статус код
    /// </summary>
    public int? HttpStatusCode { get; set; }

    /// <summary>
    /// Сообщение об ошибке
    /// </summary>
    [Column(TypeName = "text")]
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Stack trace ошибки (только для критических ошибок)
    /// </summary>
    [Column(TypeName = "text")]
    public string? ErrorStackTrace { get; set; }

    /// <summary>
    /// Время начала запроса
    /// </summary>
    [Required]
    public DateTime RequestTimestamp { get; set; }

    /// <summary>
    /// Время получения ответа
    /// </summary>
    public DateTime? ResponseTimestamp { get; set; }

    /// <summary>
    /// Длительность запроса (миллисекунды)
    /// </summary>
    public long? DurationMs { get; set; }

    /// <summary>
    /// Количество попыток повтора
    /// </summary>
    public int RetryCount { get; set; } = 0;

    /// <summary>
    /// ID фоновой задачи (Hangfire JobId)
    /// </summary>
    [MaxLength(100)]
    public string? BackgroundJobId { get; set; }

    /// <summary>
    /// Метаданные (дополнительная информация)
    /// </summary>
    [Column(TypeName = "jsonb")]
    public string? Metadata { get; set; }
}

