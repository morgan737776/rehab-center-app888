using Microsoft.AspNetCore.Mvc;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Базовый контроллер с общими методами для всех контроллеров
/// </summary>
public abstract class BaseController : ControllerBase
{
    /// <summary>
    /// Получает Correlation ID из HttpContext
    /// Correlation ID используется для связи логов frontend и backend
    /// </summary>
    protected string GetCorrelationId()
    {
        return HttpContext.Items["CorrelationId"]?.ToString() 
            ?? HttpContext.TraceIdentifier 
            ?? "unknown";
    }
}

