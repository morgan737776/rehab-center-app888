using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using Microsoft.Extensions.DependencyInjection;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.API.Middleware;

public class AuditMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditMiddleware> _logger;

    public AuditMiddleware(RequestDelegate next, ILogger<AuditMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IServiceProvider serviceProvider)
    {
        // Пропускаем запрос дальше сразу
        await _next(context);

        // Логируем ПОСЛЕ обработки запроса, чтобы не блокировать ответ
        if (ShouldLogRequest(context))
        {
            try
            {
                await LogRequestAsync(context, serviceProvider);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка в AuditMiddleware при логировании: {Message}", ex.Message);
                // Не пробрасываем исключение, чтобы не сломать ответ
            }
        }
    }

    private static bool ShouldLogRequest(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLower() ?? "";
        return !path.StartsWith("/swagger") && 
               !path.StartsWith("/health") && 
               !path.StartsWith("/hubs") &&
               !path.StartsWith("/_vs");
    }

    private async Task LogRequestAsync(HttpContext context, IServiceProvider serviceProvider)
    {
        // ✅ ЭТАП 2: Используем IAuditService для асинхронного сохранения через очередь
        using var scope = serviceProvider.CreateScope();
        var auditService = scope.ServiceProvider.GetRequiredService<RehabCenter.Application.Services.Interfaces.IAuditService>();
        
        try
        {
            var userId = context.User?.Identity?.IsAuthenticated == true
                ? context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
                : null;

            var correlationId = context.Items["CorrelationId"]?.ToString();
            
            await auditService.LogActionAsync(
                userId: userId ?? "anonymous",
                action: $"{context.Request.Method} {context.Request.Path}",
                entityType: context.Request.Path.Value ?? "",
                entityId: null,
                description: null,
                ipAddress: context.Connection.RemoteIpAddress?.ToString(),
                userAgent: context.Request.Headers["User-Agent"].ToString(),
                changes: null,
                correlationId: correlationId);
        }
        catch (Exception ex)
        {
            // Игнорируем ошибки логирования, чтобы не сломать ответ
            _logger.LogError(ex, "Ошибка при записи в журнал аудита: {Message}", ex.Message);
        }
    }
}

public static class AuditMiddlewareExtensions
{
    public static IApplicationBuilder UseAuditMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AuditMiddleware>();
    }
}


