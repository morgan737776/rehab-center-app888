namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для обработки экстренного доступа (Break-glass Access)
/// Используется для критических ситуаций, когда врачу нужен доступ к данным пациента,
/// к которым у него нет обычных прав доступа
/// </summary>
public interface IBreakGlassService
{
    /// <summary>
    /// Запросить экстренный доступ к ресурсу
    /// </summary>
    /// <param name="userId">ID пользователя, запрашивающего доступ</param>
    /// <param name="resourceId">ID ресурса, к которому требуется доступ (например, PatientId)</param>
    /// <param name="resourceType">Тип ресурса (Patient, Document, Encounter и т.д.)</param>
    /// <param name="reason">Обязательная причина доступа</param>
    /// <param name="durationMinutes">Длительность доступа в минутах (по умолчанию 30 минут)</param>
    /// <param name="ipAddress">IP адрес клиента (для аудита)</param>
    /// <param name="userAgent">User Agent браузера (для аудита)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Токен экстренного доступа</returns>
    Task<BreakGlassAccessResult> RequestAccessAsync(
        Guid userId,
        Guid resourceId,
        string resourceType,
        string reason,
        int durationMinutes = 30,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить, активен ли экстренный доступ для пользователя и ресурса
    /// </summary>
    Task<bool> IsAccessActiveAsync(
        Guid userId,
        Guid resourceId,
        string resourceType,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Отозвать экстренный доступ
    /// </summary>
    Task RevokeAccessAsync(
        Guid accessId,
        Guid revokedByUserId,
        string? reason = null,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Результат запроса экстренного доступа
/// </summary>
public class BreakGlassAccessResult
{
    public Guid AccessId { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int DurationMinutes { get; set; }
    public string Reason { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public Guid ResourceId { get; set; }
    public string ResourceType { get; set; } = string.Empty;
}

