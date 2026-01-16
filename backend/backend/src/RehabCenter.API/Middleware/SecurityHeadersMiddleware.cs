using Microsoft.AspNetCore.Http;

namespace RehabCenter.API.Middleware;

/// <summary>
/// Middleware для добавления Security Headers
/// </summary>
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<SecurityHeadersMiddleware> _logger;

    public SecurityHeadersMiddleware(RequestDelegate next, ILogger<SecurityHeadersMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // X-Content-Type-Options - предотвращает MIME-sniffing
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");

        // X-Frame-Options - защита от clickjacking
        context.Response.Headers.Append("X-Frame-Options", "DENY");

        // X-XSS-Protection - дополнительная защита от XSS (для старых браузеров)
        context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");

        // Referrer-Policy - контроль передачи referrer информации
        context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

        // Permissions-Policy - контроль доступа к функциям браузера
        context.Response.Headers.Append("Permissions-Policy", 
            "geolocation=(), microphone=(), camera=()");

        // Content-Security-Policy - защита от XSS и injection атак
        // Настройка для API - разрешаем только собственный origin
        var csp = "default-src 'self'; " +
                  "script-src 'self'; " +
                  "style-src 'self' 'unsafe-inline'; " +
                  "img-src 'self' data: https:; " +
                  "font-src 'self' data:; " +
                  "connect-src 'self' ws: wss:; " +
                  "frame-ancestors 'none'; " +
                  "base-uri 'self'; " +
                  "form-action 'self';";
        
        context.Response.Headers.Append("Content-Security-Policy", csp);

        // Strict-Transport-Security - принудительное использование HTTPS
        // Только для HTTPS запросов
        if (context.Request.IsHttps)
        {
            context.Response.Headers.Append("Strict-Transport-Security", 
                "max-age=31536000; includeSubDomains; preload");
        }

        // Проверяем, является ли origin "trustworthy" (HTTPS или localhost)
        // COOP и COEP заголовки игнорируются браузером для HTTP соединений с IP адресами
        var isTrustworthyOrigin = context.Request.IsHttps || 
                                   context.Request.Host.Host == "localhost" || 
                                   context.Request.Host.Host == "127.0.0.1" ||
                                   context.Request.Host.Host == "::1";

        if (isTrustworthyOrigin)
        {
            // Cross-Origin-Embedder-Policy - защита от cross-origin leaks
            context.Response.Headers.Append("Cross-Origin-Embedder-Policy", "require-corp");

            // Cross-Origin-Opener-Policy - изоляция cross-origin окон
            context.Response.Headers.Append("Cross-Origin-Opener-Policy", "same-origin");
        }

        // Cross-Origin-Resource-Policy - контроль cross-origin ресурсов
        // Этот заголовок можно устанавливать всегда
        context.Response.Headers.Append("Cross-Origin-Resource-Policy", "same-origin");

        await _next(context);
    }
}

public static class SecurityHeadersMiddlewareExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SecurityHeadersMiddleware>();
    }
}

