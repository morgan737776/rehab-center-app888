using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace RehabCenter.API.Middleware;

/// <summary>
/// Middleware для логирования производительности запросов
/// </summary>
public class PerformanceLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<PerformanceLoggingMiddleware> _logger;

    public PerformanceLoggingMiddleware(RequestDelegate next, ILogger<PerformanceLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var path = context.Request.Path.Value ?? "";
        var method = context.Request.Method;

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            var elapsedMs = stopwatch.ElapsedMilliseconds;

            // Логируем только медленные запросы (>500ms) или важные endpoints
            if (elapsedMs > 500 || path.Contains("/api/dashboard") || path.Contains("/api/appointments"))
            {
                _logger.LogWarning(
                    "Медленный запрос: {Method} {Path} выполнен за {ElapsedMs}ms, Status: {StatusCode}",
                    method,
                    path,
                    elapsedMs,
                    context.Response.StatusCode);
            }
            else if (elapsedMs > 1000)
            {
                _logger.LogError(
                    "Очень медленный запрос: {Method} {Path} выполнен за {ElapsedMs}ms, Status: {StatusCode}",
                    method,
                    path,
                    elapsedMs,
                    context.Response.StatusCode);
            }
        }
    }
}

public static class PerformanceLoggingMiddlewareExtensions
{
    public static IApplicationBuilder UsePerformanceLogging(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<PerformanceLoggingMiddleware>();
    }
}

