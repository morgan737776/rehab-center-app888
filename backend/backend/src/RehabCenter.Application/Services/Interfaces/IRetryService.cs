namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Интерфейс для сервиса повторных попыток выполнения операций
/// </summary>
public interface IRetryService
{
    /// <summary>
    /// Выполнить операцию с повторными попытками при ошибке
    /// </summary>
    /// <typeparam name="T">Тип возвращаемого значения</typeparam>
    /// <param name="operation">Операция для выполнения</param>
    /// <param name="maxRetries">Максимальное количество попыток (по умолчанию 3)</param>
    /// <param name="baseDelaySeconds">Базовая задержка в секундах для exponential backoff (по умолчанию 1)</param>
    /// <returns>Результат операции</returns>
    Task<T> ExecuteWithRetryAsync<T>(
        Func<Task<T>> operation,
        int maxRetries = 3,
        int baseDelaySeconds = 1);

    /// <summary>
    /// Выполнить операцию без возвращаемого значения с повторными попытками
    /// </summary>
    Task ExecuteWithRetryAsync(
        Func<Task> operation,
        int maxRetries = 3,
        int baseDelaySeconds = 1);
}

