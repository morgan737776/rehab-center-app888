using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace RehabCenter.API.Middleware;

/// <summary>
/// Middleware для добавления структурированного контекста в логи
/// Автоматически добавляет UserId, PatientId, TraceId в каждый лог
/// </summary>
public class StructuredLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<StructuredLoggingMiddleware> _logger;

    public StructuredLoggingMiddleware(
        RequestDelegate next,
        ILogger<StructuredLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Получаем UserId из claims
        var userId = context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userName = context.User?.FindFirst(ClaimTypes.Name)?.Value;

        // Получаем Correlation ID из заголовков
        var correlationId = context.Request.Headers["X-Correlation-ID"].FirstOrDefault() ??
                           context.Response.Headers["X-Correlation-ID"].FirstOrDefault() ??
                           Guid.NewGuid().ToString();

        // Пытаемся извлечь PatientId из пути запроса или query параметров
        var patientId = ExtractPatientId(context);

        // Создаем scope с контекстом для всех логов в этом запросе
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["UserId"] = userId ?? "anonymous",
            ["UserName"] = userName ?? "anonymous",
            ["CorrelationId"] = correlationId,
            ["TraceId"] = correlationId, // Для совместимости
            ["RequestPath"] = context.Request.Path,
            ["RequestMethod"] = context.Request.Method,
        }))
        {
            // Добавляем PatientId в scope, если он найден
            if (!string.IsNullOrEmpty(patientId))
            {
                using (_logger.BeginScope(new Dictionary<string, object>
                {
                    ["PatientId"] = patientId
                }))
                {
                    await _next(context);
                }
            }
            else
            {
                await _next(context);
            }
        }
    }

    /// <summary>
    /// Извлекает PatientId из пути запроса или query параметров
    /// </summary>
    private string? ExtractPatientId(HttpContext context)
    {
        // Проверяем путь запроса (например, /api/patients/{id})
        var path = context.Request.Path.Value ?? "";
        
        // Паттерны для извлечения PatientId из пути
        var patterns = new[]
        {
            @"/patients/([a-f0-9-]{36})", // UUID
            @"/patients/(\d+)", // Числовой ID
            @"patientId=([a-f0-9-]{36})", // Query параметр
            @"patientId=(\d+)", // Query параметр числовой
            @"patient_id=([a-f0-9-]{36})", // Альтернативный формат
        };

        foreach (var pattern in patterns)
        {
            var match = System.Text.RegularExpressions.Regex.Match(path, pattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (match.Success && match.Groups.Count > 1)
            {
                return match.Groups[1].Value;
            }
        }

        // Проверяем query параметры
        if (context.Request.Query.TryGetValue("patientId", out var patientIdValue))
        {
            return patientIdValue.ToString();
        }

        if (context.Request.Query.TryGetValue("patient_id", out var patientIdValue2))
        {
            return patientIdValue2.ToString();
        }

        // Проверяем body для POST/PUT запросов (только для JSON)
        if ((context.Request.Method == "POST" || context.Request.Method == "PUT" || context.Request.Method == "PATCH") &&
            context.Request.ContentType?.Contains("application/json") == true)
        {
            // Не читаем body здесь, так как это может нарушить последующее чтение
            // PatientId будет добавлен в контроллере через LogContext
        }

        return null;
    }
}







