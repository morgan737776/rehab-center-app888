namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для управления безопасностью и экстренным доступом (Break-Glass)
/// </summary>
public interface ISecurityService
{
    /// <summary>
    /// Запросить экстренный доступ к ресурсу (Break-Glass Access)
    /// </summary>
    /// <param name="staffId">ID сотрудника, запрашивающего доступ</param>
    /// <param name="resourceId">ID ресурса (например, PatientId)</param>
    /// <param name="resourceType">Тип ресурса (Patient, Document, Encounter)</param>
    /// <param name="reason">Причина доступа (обязательно)</param>
    /// <param name="ipAddress">IP адрес запроса</param>
    /// <param name="userAgent">User Agent браузера</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Токен доступа для временного использования</returns>
    Task<string> RequestEmergencyAccessAsync(
        Guid staffId,
        Guid resourceId,
        string resourceType,
        string reason,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить валидность токена экстренного доступа
    /// </summary>
    Task<bool> ValidateEmergencyAccessTokenAsync(
        string token,
        Guid resourceId,
        string resourceType,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Отозвать экстренный доступ
    /// </summary>
    Task<bool> RevokeEmergencyAccessAsync(
        string token,
        Guid revokedByStaffId,
        string? reason = null,
        CancellationToken cancellationToken = default);
}







