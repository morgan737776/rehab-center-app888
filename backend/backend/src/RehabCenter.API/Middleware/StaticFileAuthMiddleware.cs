using System.Security.Claims;

namespace RehabCenter.API.Middleware;

/// <summary>
/// Middleware для авторизации доступа к статическим файлам
/// </summary>
public class StaticFileAuthMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<StaticFileAuthMiddleware> _logger;
    private readonly string[] _publicPaths = { "/uploads/avatars", "/uploads/public" };

    public StaticFileAuthMiddleware(RequestDelegate next, ILogger<StaticFileAuthMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "";
        
        // Проверяем, является ли путь запросом к uploads
        if (path.StartsWith("/uploads", StringComparison.OrdinalIgnoreCase))
        {
            // Проверяем, является ли путь публичным
            var isPublicPath = _publicPaths.Any(publicPath => path.StartsWith(publicPath, StringComparison.OrdinalIgnoreCase));
            
            if (!isPublicPath)
            {
                // Для защищенных файлов требуется авторизация
                if (!context.User.Identity?.IsAuthenticated ?? true)
                {
                    _logger.LogWarning("Unauthorized access attempt to protected file: {Path} from IP: {IpAddress}", 
                        path, context.Connection.RemoteIpAddress?.ToString());
                    
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsync("Unauthorized");
                    return;
                }

                // Дополнительная проверка: только авторизованные пользователи могут получать доступ к файлам
                var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    _logger.LogWarning("User ID not found in token for file access: {Path}", path);
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsync("Unauthorized");
                    return;
                }
            }
        }

        await _next(context);
    }
}

public static class StaticFileAuthMiddlewareExtensions
{
    public static IApplicationBuilder UseStaticFileAuth(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<StaticFileAuthMiddleware>();
    }
}

