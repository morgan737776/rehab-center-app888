using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для выполнения операций с автоматическими повторными попытками
/// </summary>
public class RetryService : IRetryService
{
    private readonly ILogger<RetryService> _logger;

    public RetryService(ILogger<RetryService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Выполнить операцию с повторными попытками при ошибке
    /// </summary>
    /// <typeparam name="T">Тип возвращаемого значения</typeparam>
    /// <param name="operation">Операция для выполнения</param>
    /// <param name="maxRetries">Максимальное количество попыток (по умолчанию 3)</param>
    /// <param name="baseDelaySeconds">Базовая задержка в секундах для exponential backoff (по умолчанию 1)</param>
    /// <returns>Результат операции</returns>
    public async Task<T> ExecuteWithRetryAsync<T>(
        Func<Task<T>> operation,
        int maxRetries = 3,
        int baseDelaySeconds = 1)
    {
        Exception? lastException = null;

        for (int attempt = 0; attempt < maxRetries; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (Exception ex) when (attempt < maxRetries - 1)
            {
                lastException = ex;
                var delay = TimeSpan.FromSeconds(baseDelaySeconds * Math.Pow(2, attempt)); // Exponential backoff
                
                _logger.LogWarning(
                    ex,
                    "Operation failed on attempt {Attempt}/{MaxRetries}. Retrying after {Delay}ms. Error: {ErrorMessage}",
                    attempt + 1,
                    maxRetries,
                    delay.TotalMilliseconds,
                    ex.Message);

                await Task.Delay(delay);
            }
        }

        _logger.LogError(
            lastException,
            "Operation failed after {MaxRetries} retries",
            maxRetries);

        throw new Exception(
            $"Operation failed after {maxRetries} retries",
            lastException);
    }

    /// <summary>
    /// Выполнить операцию без возвращаемого значения с повторными попытками
    /// </summary>
    public async Task ExecuteWithRetryAsync(
        Func<Task> operation,
        int maxRetries = 3,
        int baseDelaySeconds = 1)
    {
        await ExecuteWithRetryAsync(async () =>
        {
            await operation();
            return true;
        }, maxRetries, baseDelaySeconds);
    }
}

