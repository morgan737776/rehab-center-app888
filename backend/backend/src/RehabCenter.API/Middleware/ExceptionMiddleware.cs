using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using System.Security.Authentication;
using RehabCenter.Core.Exceptions;

namespace RehabCenter.API.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var correlationId = context.Items["CorrelationId"]?.ToString() ?? "unknown";
        var path = context.Request.Path.Value ?? "";
        var method = context.Request.Method;
        var userId = context.User?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "anonymous";
        var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        // Определяем тип ошибки и статус код
        var (statusCode, errorMessage, logLevel) = DetermineErrorType(exception);

        // Детальное логирование
        var logMessage = "Ошибка при обработке запроса: {Method} {Path}, UserId: {UserId}, CorrelationId: {CorrelationId}, IP: {IpAddress}, StatusCode: {StatusCode}, Error: {Error}";
        var logParameters = new object[]
        {
            method,
            path,
            userId,
            correlationId,
            ipAddress,
            statusCode,
            exception.Message
        };

        // Логируем с соответствующим уровнем
        switch (logLevel)
        {
            case LogLevel.Error:
                _logger.LogError(exception, logMessage, logParameters);
                break;
            case LogLevel.Warning:
                _logger.LogWarning(exception, logMessage, logParameters);
                break;
            case LogLevel.Information:
                _logger.LogInformation(exception, logMessage, logParameters);
                break;
            default:
                _logger.LogError(exception, logMessage, logParameters);
                break;
        }

        // Дополнительное логирование для критических ошибок
        if (statusCode == 500)
        {
            _logger.LogError(
                "Детали критической ошибки: StackTrace: {StackTrace}, InnerException: {InnerException}",
                exception.StackTrace,
                exception.InnerException?.Message);
        }

        // Формируем ответ
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        // Извлекаем дополнительную информацию из исключений
        Dictionary<string, string[]>? validationErrors = null;
        string? resourceType = null;
        object? resourceId = null;
        
        if (exception is ValidationException validationEx)
        {
            validationErrors = validationEx.Errors;
        }
        
        if (exception is NotFoundException notFoundEx)
        {
            resourceType = notFoundEx.ResourceType;
            resourceId = notFoundEx.ResourceId;
        }
        
        var response = new
        {
            error = new
            {
                message = errorMessage,
                details = exception.Message,
                correlationId = correlationId,
                timestamp = DateTime.UtcNow,
                path = path,
                method = method,
                // Добавляем детали валидации для ValidationException
                validationErrors = validationErrors,
                // Добавляем информацию о ресурсе для NotFoundException
                resourceType = resourceType,
                resourceId = resourceId,
#if DEBUG
                // В DEBUG режиме добавляем stack trace для отладки
                stackTrace = exception.StackTrace,
                innerException = exception.InnerException != null ? new
                {
                    message = exception.InnerException.Message,
                    stackTrace = exception.InnerException.StackTrace
                } : null
#endif
            }
        };

        var jsonResponse = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(jsonResponse);
    }

    private (int statusCode, string errorMessage, LogLevel logLevel) DetermineErrorType(Exception exception)
    {
        return exception switch
        {
            // Кастомные исключения
            NotFoundException notFoundEx => (404, notFoundEx.Message, LogLevel.Information),
            ValidationException validationEx => (400, validationEx.Message, LogLevel.Warning),
            UnauthorizedException unauthorizedEx => (401, unauthorizedEx.Message, LogLevel.Warning),
            ForbiddenException forbiddenEx => (403, forbiddenEx.Message, LogLevel.Warning),
            
            // Стандартные исключения
            UnauthorizedAccessException => (401, "Не авторизован", LogLevel.Warning),
            AuthenticationException => (401, "Ошибка аутентификации", LogLevel.Warning),
            ArgumentNullException => (400, "Неверный запрос: отсутствует обязательный параметр", LogLevel.Warning),
            ArgumentException => (400, "Неверный запрос", LogLevel.Warning),
            KeyNotFoundException => (404, "Ресурс не найден", LogLevel.Information),
            DbUpdateConcurrencyException => (409, "Конфликт обновления данных. Ресурс был изменен другим пользователем.", LogLevel.Warning),
            DbUpdateException => (500, "Ошибка базы данных", LogLevel.Error),
            TimeoutException => (504, "Превышено время ожидания", LogLevel.Warning),
            _ => (500, "Произошла внутренняя ошибка сервера", LogLevel.Error)
        };
    }
}

public static class ExceptionMiddlewareExtensions
{
    public static IApplicationBuilder UseExceptionMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<ExceptionMiddleware>();
    }
}


