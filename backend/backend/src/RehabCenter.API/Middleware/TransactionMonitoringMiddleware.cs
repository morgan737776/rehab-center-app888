using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Threading.Tasks;

namespace RehabCenter.API.Middleware;

/// <summary>
/// Middleware для мониторинга транзакций БД
/// Логирует длительные транзакции и отправляет алерты на deadlocks
/// </summary>
public class TransactionMonitoringMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TransactionMonitoringMiddleware> _logger;

    public TransactionMonitoringMiddleware(
        RequestDelegate next,
        ILogger<TransactionMonitoringMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var correlationId = context.Items["CorrelationId"]?.ToString() ?? "unknown";

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // Проверяем на deadlock (PostgreSQL возвращает 40001 для serialization failures)
            if (ex.Message.Contains("deadlock") || 
                ex.Message.Contains("40P01") || 
                ex.Message.Contains("serialization failure") ||
                ex.Message.Contains("could not serialize access"))
            {
                _logger.LogError(ex, 
                    "[Deadlock Detected] CorrelationId: {CorrelationId}, Path: {Path}, Method: {Method}",
                    correlationId, context.Request.Path, context.Request.Method);
                
                // Отправляем алерт (можно интегрировать с Prometheus/Alertmanager)
                // TODO: Интегрировать с системой алертов
            }

            throw;
        }
        finally
        {
            stopwatch.Stop();
            var elapsedMs = stopwatch.ElapsedMilliseconds;

            // Логируем длительные запросы (> 5 секунд)
            if (elapsedMs > 5000)
            {
                _logger.LogWarning(
                    "[Long Transaction] CorrelationId: {CorrelationId}, Path: {Path}, Method: {Method}, Duration: {ElapsedMs}ms",
                    correlationId, context.Request.Path, context.Request.Method, elapsedMs);
            }
        }
    }
}

public static class TransactionMonitoringMiddlewareExtensions
{
    public static IApplicationBuilder UseTransactionMonitoring(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<TransactionMonitoringMiddleware>();
    }
}

