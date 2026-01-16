using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace RehabCenter.API.Middleware;

/// <summary>
/// Middleware для добавления Correlation ID к каждому запросу
/// Позволяет отслеживать запросы от frontend до backend в логах
/// </summary>
public class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;
    private const string CorrelationIdHeader = "X-Correlation-ID";

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Получаем или создаём Correlation ID
        var correlationId = context.Request.Headers[CorrelationIdHeader].FirstOrDefault()
            ?? context.TraceIdentifier
            ?? Guid.NewGuid().ToString();

        // Добавляем в заголовки ответа
        context.Response.Headers[CorrelationIdHeader] = correlationId;
        
        // Сохраняем в HttpContext.Items для использования в контроллерах
        context.Items["CorrelationId"] = correlationId;
        
        // Добавляем в Activity для distributed tracing
        Activity.Current?.SetTag("correlation.id", correlationId);
        
        // Добавляем в лог контекст
        var logger = context.RequestServices.GetRequiredService<ILogger<CorrelationIdMiddleware>>();
        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = correlationId }))
        {
            await _next(context);
        }
    }
}

