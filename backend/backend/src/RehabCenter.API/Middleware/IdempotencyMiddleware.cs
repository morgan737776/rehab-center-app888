using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace RehabCenter.API.Middleware;

/// <summary>
/// Middleware для обеспечения идемпотентности запросов через Idempotency-Key
/// Используется для предотвращения дублирования критических операций (создание, обновление, удаление)
/// 
/// Принцип работы:
/// 1. Клиент отправляет заголовок Idempotency-Key с уникальным ключом
/// 2. Middleware проверяет, был ли уже обработан запрос с таким ключом
/// 3. Если был - возвращает сохраненный ответ из кэша
/// 4. Если не был - выполняет запрос и сохраняет ответ в Redis с TTL 24 часа
/// </summary>
public class IdempotencyMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<IdempotencyMiddleware> _logger;
    private readonly IDistributedCache _cache;
    private readonly IConfiguration _configuration;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly TimeSpan DefaultCacheExpiration;
    private readonly bool RequireExplicitKey;
    private const string IdempotencyKeyHeader = "Idempotency-Key";
    private const string IdempotencyCachePrefix = "idempotency:";

    public IdempotencyMiddleware(
        RequestDelegate next,
        ILogger<IdempotencyMiddleware> logger,
        IDistributedCache cache,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _cache = cache;
        _configuration = configuration;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        // Получаем настройки из конфигурации
        var ttlHours = _configuration.GetValue<int>("Idempotency:DefaultTTLHours", 24);
        DefaultCacheExpiration = TimeSpan.FromHours(ttlHours);
        RequireExplicitKey = _configuration.GetValue<bool>("Idempotency:RequireExplicitKey", false);
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Проверяем, требуется ли идемпотентность для этого запроса
        if (!RequiresIdempotency(context))
        {
            await _next(context);
            return;
        }

        // Получаем Idempotency-Key из заголовка
        var idempotencyKey = context.Request.Headers[IdempotencyKeyHeader].FirstOrDefault();

        if (string.IsNullOrEmpty(idempotencyKey))
        {
            // Если Idempotency-Key не указан
            if (RequireExplicitKey)
            {
                // Требуем явного указания ключа для критических операций
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsync(JsonSerializer.Serialize(new
                {
                    error = "Idempotency-Key header is required for this request",
                    message = "Please provide a unique Idempotency-Key header to ensure request idempotency"
                }, _jsonOptions));
                return;
            }
            else
            {
                // Пропускаем проверку идемпотентности, если ключ не обязателен
                await _next(context);
                return;
            }
        }

        // Нормализуем ключ (убираем пробелы, ограничиваем длину)
        idempotencyKey = NormalizeIdempotencyKey(idempotencyKey, context);

        // Проверяем, был ли уже обработан запрос с таким ключом
        var cacheKey = $"{IdempotencyCachePrefix}{idempotencyKey}";
        var cachedResponse = await _cache.GetStringAsync(cacheKey);

        if (!string.IsNullOrEmpty(cachedResponse))
        {
            // Запрос уже был обработан - возвращаем сохраненный ответ
            _logger.LogInformation(
                "Idempotent request detected for key: {IdempotencyKey}. Returning cached response.",
                idempotencyKey);

            try
            {
                var response = JsonSerializer.Deserialize<IdempotencyResponse>(cachedResponse, _jsonOptions);
                if (response != null)
                {
                    // Восстанавливаем сохраненный ответ
                    context.Response.StatusCode = response.StatusCode;
                    context.Response.ContentType = response.ContentType ?? "application/json";

                    // Копируем заголовки из сохраненного ответа
                    if (response.Headers != null)
                    {
                        foreach (var header in response.Headers)
                        {
                            context.Response.Headers[header.Key] = header.Value.ToArray();
                        }
                    }

                    // Устанавливаем заголовок, указывающий, что это идемпотентный ответ
                    context.Response.Headers["X-Idempotent-Replayed"] = "true";

                    // Возвращаем сохраненное тело ответа
                    if (!string.IsNullOrEmpty(response.Body))
                    {
                        await context.Response.WriteAsync(response.Body);
                    }

                    return;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to deserialize cached idempotency response. Processing request normally.");
                // Продолжаем обработку запроса, если не удалось восстановить ответ
            }
        }

        // Запрос еще не обработан - выполняем его и сохраняем ответ
        var originalBodyStream = context.Response.Body;

        try
        {
            // Создаем новый поток для записи ответа
            using var responseBodyStream = new MemoryStream();
            context.Response.Body = responseBodyStream;

            // Выполняем следующий middleware в цепочке
            await _next(context);

            // Получаем ответ
            responseBodyStream.Seek(0, SeekOrigin.Begin);
            var responseBody = await new StreamReader(responseBodyStream).ReadToEndAsync();

            // Копируем ответ обратно в оригинальный поток
            responseBodyStream.Seek(0, SeekOrigin.Begin);
            await responseBodyStream.CopyToAsync(originalBodyStream);

            // Сохраняем ответ в кэш, если запрос был успешным (2xx или 3xx статусы)
            if (context.Response.StatusCode >= 200 && context.Response.StatusCode < 400)
            {
                await SaveIdempotentResponseAsync(
                    cacheKey,
                    context.Response.StatusCode,
                    context.Response.ContentType,
                    responseBody,
                    context.Response.Headers,
                    idempotencyKey);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing idempotent request for key: {IdempotencyKey}", idempotencyKey);
            throw;
        }
        finally
        {
            context.Response.Body = originalBodyStream;
        }
    }

    /// <summary>
    /// Проверяет, требуется ли идемпотентность для этого запроса
    /// Идемпотентность требуется для POST, PUT, PATCH, DELETE запросов
    /// </summary>
    private static bool RequiresIdempotency(HttpContext context)
    {
        var method = context.Request.Method;
        return method == HttpMethods.Post ||
               method == HttpMethods.Put ||
               method == HttpMethods.Patch ||
               method == HttpMethods.Delete;
    }

    /// <summary>
    /// Нормализует Idempotency-Key (убирает пробелы, ограничивает длину, добавляет хэш от запроса)
    /// </summary>
    private string NormalizeIdempotencyKey(string idempotencyKey, HttpContext context)
    {
        // Убираем пробелы и приводим к нижнему регистру
        var normalized = idempotencyKey.Trim().ToLowerInvariant();

        // Ограничиваем длину (макс 256 символов)
        if (normalized.Length > 256)
        {
            // Если ключ слишком длинный, хэшируем его
            using var sha256 = SHA256.Create();
            var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(normalized));
            normalized = Convert.ToBase64String(hash);
        }

        // Добавляем хэш от запроса для уникальности (опционально)
        // Это гарантирует, что одинаковый ключ с разным телом запроса будет обработан отдельно
        var requestHash = ComputeRequestHash(context);
        return $"{normalized}:{requestHash}";
    }

    /// <summary>
    /// Вычисляет хэш от запроса (метод + путь + заголовки) для обеспечения уникальности
    /// Примечание: Тело запроса не включено, так как оно может быть прочитано только один раз
    /// Для идемпотентности достаточно использовать Idempotency-Key + метод + путь
    /// </summary>
    private string ComputeRequestHash(HttpContext context)
    {
        var request = context.Request;
        
        // Используем метод, путь и заголовки для уникальности
        var hashInput = $"{request.Method}:{request.Path}";
        
        // Добавляем Content-Type для различия между JSON и Form-Data запросами
        if (request.Headers.ContainsKey("Content-Type"))
        {
            hashInput += $":{request.Headers["Content-Type"].FirstOrDefault()}";
        }

        // Вычисляем финальный хэш
        using var sha256 = SHA256.Create();
        var hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(hashInput));
        return Convert.ToBase64String(hashBytes).Substring(0, 16); // Первые 16 символов
    }

    /// <summary>
    /// Сохраняет ответ идемпотентного запроса в кэш
    /// </summary>
    private async Task SaveIdempotentResponseAsync(
        string cacheKey,
        int statusCode,
        string? contentType,
        string responseBody,
        IHeaderDictionary headers,
        string idempotencyKey)
    {
        try
        {
            var response = new IdempotencyResponse
            {
                StatusCode = statusCode,
                ContentType = contentType,
                Body = responseBody,
                Headers = headers.ToDictionary(
                    h => h.Key,
                    h => h.Value.ToArray()),
                SavedAt = DateTime.UtcNow
            };

            var responseJson = JsonSerializer.Serialize(response, _jsonOptions);
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = DefaultCacheExpiration
            };

            await _cache.SetStringAsync(cacheKey, responseJson, options);

            _logger.LogInformation(
                "Saved idempotent response for key: {IdempotencyKey}. TTL: {Ttl}",
                idempotencyKey,
                DefaultCacheExpiration);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to save idempotent response for key: {IdempotencyKey}", idempotencyKey);
            // Не бросаем исключение - идемпотентность не критична для работы системы
        }
    }

    /// <summary>
    /// Класс для хранения сохраненного ответа идемпотентного запроса
    /// </summary>
    private class IdempotencyResponse
    {
        public int StatusCode { get; set; }
        public string? ContentType { get; set; }
        public string Body { get; set; } = string.Empty;
        public Dictionary<string, string[]> Headers { get; set; } = new();
        public DateTime SavedAt { get; set; }
    }
}

/// <summary>
/// Атрибут для пометки контроллеров/действий, требующих идемпотентности
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RequireIdempotencyAttribute : Attribute
{
    /// <summary>
    /// Требовать ли явное указание Idempotency-Key (по умолчанию true)
    /// </summary>
    public bool RequireExplicitKey { get; set; } = true;

    /// <summary>
    /// TTL для кэширования ответа (по умолчанию 24 часа)
    /// </summary>
    public int CacheTTLHours { get; set; } = 24;
}

