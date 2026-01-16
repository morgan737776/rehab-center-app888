using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для централизованного логирования аудита
/// </summary>
public interface IAuditService
{
    /// <summary>
    /// Логирование действия пользователя
    /// </summary>
    Task LogActionAsync(
        string userId,
        string action,
        string entityType,
        string? entityId = null,
        string? description = null,
        string? ipAddress = null,
        string? userAgent = null,
        Dictionary<string, object>? changes = null,
        string? correlationId = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Логирование изменения ЭМК
    /// </summary>
    Task LogEMKChangeAsync(
        string userId,
        Guid emkId,
        string action,
        Dictionary<string, object>? oldValues = null,
        Dictionary<string, object>? newValues = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Логирование изменения расписания
    /// </summary>
    Task LogScheduleChangeAsync(
        string userId,
        Guid scheduleId,
        string action,
        Dictionary<string, object>? changes = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Логирование доступа к персональным данным
    /// </summary>
    Task LogPersonalDataAccessAsync(
        string userId,
        Guid patientId,
        string accessType,
        string? reason = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Логирование экспорта данных
    /// </summary>
    Task LogExportAsync(
        string userId,
        string exportType,
        string? entityType = null,
        Dictionary<string, object>? parameters = null,
        string? ipAddress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получение журнала аудита с фильтрами
    /// </summary>
    Task<(List<AuditLog> logs, int totalCount)> GetAuditLogsAsync(
        string? userId = null,
        string? action = null,
        string? entityType = null,
        string? entityId = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        int page = 1,
        int pageSize = 50,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Экспорт журнала аудита в CSV
    /// </summary>
    Task<byte[]> ExportAuditLogsToCsvAsync(
        string? userId = null,
        string? action = null,
        string? entityType = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Экспорт журнала аудита в Excel
    /// </summary>
    Task<byte[]> ExportAuditLogsToExcelAsync(
        string? userId = null,
        string? action = null,
        string? entityType = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Удаление старых записей аудита (старше указанного количества дней)
    /// </summary>
    Task<int> CleanupOldAuditLogsAsync(int? daysToKeep = null, CancellationToken cancellationToken = default);
}





