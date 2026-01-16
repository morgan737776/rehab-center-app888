namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы с распределенным кэшем (Redis)
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Получить значение из кэша
    /// </summary>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Сохранить значение в кэш
    /// </summary>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Удалить значение из кэша
    /// </summary>
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Удалить все ключи по паттерну
    /// </summary>
    Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить существование ключа
    /// </summary>
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Сохранить значение в кэш с тегами для групповой инвалидации
    /// </summary>
    Task SetWithTagsAsync<T>(string key, T value, string[] tags, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Инвалидировать все ключи с указанным тегом
    /// </summary>
    Task InvalidateByTagAsync(string tag, CancellationToken cancellationToken = default);

    /// <summary>
    /// Инвалидировать все ключи с указанными тегами
    /// </summary>
    Task InvalidateByTagsAsync(string[] tags, CancellationToken cancellationToken = default);
}

