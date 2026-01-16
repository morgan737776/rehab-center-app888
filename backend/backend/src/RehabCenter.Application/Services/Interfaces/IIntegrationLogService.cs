namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для логирования интеграций с внешними системами
/// </summary>
public interface IIntegrationLogService
{
    /// <summary>
    /// Логировать запрос к внешней системе
    /// </summary>
    Task<Guid> LogRequestAsync(
        string integrationType,
        string operation,
        string direction,
        Guid? entityId = null,
        string? entityType = null,
        string? externalId = null,
        string? requestUrl = null,
        string? httpMethod = null,
        string? requestBody = null,
        string? metadata = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Логировать ответ от внешней системы
    /// </summary>
    Task LogResponseAsync(
        Guid logId,
        string status,
        int? httpStatusCode = null,
        string? responseBody = null,
        string? errorMessage = null,
        string? errorStackTrace = null,
        long? durationMs = null,
        int retryCount = 0,
        string? backgroundJobId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить логи интеграции для сущности
    /// </summary>
    Task<List<IntegrationLogDto>> GetLogsByEntityAsync(
        Guid entityId,
        string? entityType = null,
        string? integrationType = null,
        int limit = 50,
        CancellationToken cancellationToken = default);
}

public class IntegrationLogDto
{
    public Guid Id { get; set; }
    public string IntegrationType { get; set; } = string.Empty;
    public string Direction { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? EntityType { get; set; }
    public string? ExternalId { get; set; }
    public DateTime RequestTimestamp { get; set; }
    public DateTime? ResponseTimestamp { get; set; }
    public long? DurationMs { get; set; }
    public int RetryCount { get; set; }
    public string? ErrorMessage { get; set; }
}







