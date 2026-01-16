using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для логирования активности пользователей
/// </summary>
public interface IUserActivityService
{
    /// <summary>
    /// Записать действие пользователя
    /// </summary>
    Task LogActivityAsync(
        Guid userId,
        string action,
        string? description = null,
        string? ipAddress = null,
        string? userAgent = null,
        string? entityType = null,
        Guid? entityId = null);

    /// <summary>
    /// Получить журнал активности пользователя
    /// </summary>
    Task<List<UserActivityLog>> GetUserActivityAsync(
        Guid userId,
        DateTime? startDate = null,
        DateTime? endDate = null,
        string? action = null,
        int page = 1,
        int pageSize = 50);

    /// <summary>
    /// Получить последние действия пользователя
    /// </summary>
    Task<List<UserActivityLog>> GetRecentActivityAsync(Guid userId, int count = 10);
}





