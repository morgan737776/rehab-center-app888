using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using RehabCenter.Application.Services.Interfaces;
using StackExchange.Redis;

namespace RehabCenter.Application.Services;

/// <summary>
/// Реализация сервиса кэширования с использованием Redis или in-memory cache
/// </summary>
public class CacheService : ICacheService
{
    private readonly IDistributedCache _cache;
    private readonly ILogger<CacheService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly IConnectionMultiplexer? _redis;
    private const string TagPrefix = "tag:";
    private const string KeyTagPrefix = "keytag:";

    public CacheService(
        IDistributedCache cache, 
        ILogger<CacheService> logger,
        IServiceProvider serviceProvider)
    {
        _cache = cache;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
        
        // Пытаемся получить IConnectionMultiplexer для расширенных функций (теги, паттерны)
        try
        {
            _redis = serviceProvider.GetService<IConnectionMultiplexer>();
        }
        catch
        {
            _redis = null; // Redis недоступен, работаем только через IDistributedCache
        }
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            var cachedValue = await _cache.GetStringAsync(key, cancellationToken);
            if (string.IsNullOrEmpty(cachedValue))
            {
                return null;
            }

            return JsonSerializer.Deserialize<T>(cachedValue, _jsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Ошибка при получении значения из кэша для ключа: {Key}", key);
            return null; // Fallback: возвращаем null, чтобы запрос пошел в БД
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class
    {
        try
        {
            var json = JsonSerializer.Serialize(value, _jsonOptions);
            var options = new DistributedCacheEntryOptions();

            if (expiration.HasValue)
            {
                options.AbsoluteExpirationRelativeToNow = expiration.Value;
            }

            await _cache.SetStringAsync(key, json, options, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Ошибка при сохранении значения в кэш для ключа: {Key}", key);
            // Не бросаем исключение - кэш не критичен, работаем без него
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await _cache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Ошибка при удалении ключа из кэша: {Key}", key);
        }
    }

    public async Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default)
    {
        if (_redis == null)
        {
            _logger.LogWarning("Удаление по паттерну {Pattern} требует Redis, но он недоступен", pattern);
            return;
        }

        try
        {
            var db = _redis.GetDatabase();
            var server = _redis.GetServer(_redis.GetEndPoints().First());
            var keys = new List<RedisKey>();

            await foreach (var key in server.KeysAsync(pattern: pattern))
            {
                keys.Add(key);
            }

            if (keys.Count > 0)
            {
                await db.KeyDeleteAsync(keys.ToArray());
                _logger.LogInformation("Удалено {Count} ключей по паттерну {Pattern}", keys.Count, pattern);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Ошибка при удалении ключей по паттерну {Pattern}", pattern);
        }
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var value = await _cache.GetStringAsync(key, cancellationToken);
            return !string.IsNullOrEmpty(value);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Ошибка при проверке существования ключа: {Key}", key);
            return false;
        }
    }

    public async Task SetWithTagsAsync<T>(string key, T value, string[] tags, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class
    {
        // Сохраняем значение
        await SetAsync(key, value, expiration, cancellationToken);

        if (_redis == null || tags == null || tags.Length == 0)
        {
            return; // Redis недоступен или нет тегов
        }

        try
        {
            var db = _redis.GetDatabase();
            var instanceName = "RehabCenter:";
            var fullKey = instanceName + key;

            // Для каждого тега сохраняем ключ в SET
            foreach (var tag in tags)
            {
                var tagKey = $"{TagPrefix}{tag}";
                await db.SetAddAsync(tagKey, fullKey);
                
                // Устанавливаем TTL для тега (если есть expiration)
                if (expiration.HasValue)
                {
                    await db.KeyExpireAsync(tagKey, expiration.Value);
                }
            }

            // Сохраняем список тегов для ключа (для обратного поиска)
            var keyTagKey = $"{KeyTagPrefix}{fullKey}";
            var tagArray = tags.Select(t => (RedisValue)t).ToArray();
            await db.SetAddAsync(keyTagKey, tagArray);
            
            if (expiration.HasValue)
            {
                await db.KeyExpireAsync(keyTagKey, expiration.Value);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Ошибка при сохранении тегов для ключа {Key}", key);
        }
    }

    public async Task InvalidateByTagAsync(string tag, CancellationToken cancellationToken = default)
    {
        if (_redis == null)
        {
            _logger.LogWarning("Инвалидация по тегу {Tag} требует Redis, но он недоступен", tag);
            return;
        }

        try
        {
            var db = _redis.GetDatabase();
            var tagKey = $"{TagPrefix}{tag}";
            var keys = await db.SetMembersAsync(tagKey);

            if (keys.Length > 0)
            {
                var redisKeys = new List<RedisKey>();
                foreach (var key in keys)
                {
                    redisKeys.Add((RedisKey)key.ToString());
                }
                await db.KeyDeleteAsync(redisKeys.ToArray());
                await db.KeyDeleteAsync(tagKey);
                _logger.LogInformation("Инвалидировано {Count} ключей по тегу {Tag}", keys.Length, tag);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Ошибка при инвалидации по тегу {Tag}", tag);
        }
    }

    public async Task InvalidateByTagsAsync(string[] tags, CancellationToken cancellationToken = default)
    {
        if (tags == null || tags.Length == 0)
        {
            return;
        }

        foreach (var tag in tags)
        {
            await InvalidateByTagAsync(tag, cancellationToken);
        }
    }
}

