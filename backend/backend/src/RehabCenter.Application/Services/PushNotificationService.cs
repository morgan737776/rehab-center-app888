using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Http;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Infrastructure.Data;
using System.Text.Json;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для отправки push уведомлений
/// Поддерживает Firebase Cloud Messaging (FCM) и Web Push
/// </summary>
public class PushNotificationService : IPushNotificationService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PushNotificationService> _logger;
    private readonly RehabCenterDbContext _context;
    private readonly string? _fcmServerKey;
    private readonly string? _fcmSenderId;

    public PushNotificationService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<PushNotificationService> logger,
        RehabCenterDbContext context)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
        _context = context;
        _fcmServerKey = _configuration["Push:FCM:ServerKey"];
        _fcmSenderId = _configuration["Push:FCM:SenderId"];
    }

    public async Task<bool> SendPushAsync(string userId, string title, string body, Dictionary<string, object>? data = null, CancellationToken cancellationToken = default)
    {
        try
        {
            // Получаем устройства пользователя из БД (нужно создать таблицу DeviceTokens)
            var deviceTokens = await GetUserDeviceTokensAsync(userId, cancellationToken);

            if (!deviceTokens.Any())
            {
                _logger.LogWarning("У пользователя {UserId} нет зарегистрированных устройств для push уведомлений", userId);
                return false;
            }

            var results = new List<bool>();
            foreach (var deviceToken in deviceTokens)
            {
                var success = await SendPushToDeviceAsync(deviceToken.Token, deviceToken.Platform, title, body, data, cancellationToken);
                results.Add(success);
            }

            return results.Any(r => r);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки push уведомления пользователю {UserId}", userId);
            return false;
        }
    }

    public async Task<Dictionary<string, bool>> SendPushToGroupAsync(List<string> userIds, string title, string body, Dictionary<string, object>? data = null, CancellationToken cancellationToken = default)
    {
        var results = new Dictionary<string, bool>();

        foreach (var userId in userIds)
        {
            var success = await SendPushAsync(userId, title, body, data);
            results[userId] = success;
        }

        return results;
    }

    public async Task<Dictionary<string, bool>> SendBroadcastPushAsync(string title, string body, Dictionary<string, object>? data = null, CancellationToken cancellationToken = default)
    {
        // Получаем всех активных пользователей
        var activeUsers = await _context.Users
            .Where(u => u.IsActive && u.EmailConfirmed)
            .Select(u => u.Id.ToString())
            .ToListAsync();

        return await SendPushToGroupAsync(activeUsers, title, body, data);
    }

    public async Task<bool> RegisterDeviceAsync(string userId, string deviceToken, string platform, CancellationToken cancellationToken = default)
    {
        try
        {
            var userIdGuid = Guid.Parse(userId);
            
            // Проверяем, не зарегистрировано ли уже устройство с таким токеном
            var existing = await _context.DeviceTokens
                .FirstOrDefaultAsync(dt => dt.Token == deviceToken && dt.UserId == userIdGuid, cancellationToken);

            if (existing != null)
            {
                // Обновляем существующую запись
                existing.IsActive = true;
                existing.LastUsedAt = DateTime.UtcNow;
                existing.UpdatedAt = DateTime.UtcNow;
                if (!string.IsNullOrEmpty(platform))
                    existing.Platform = platform;
            }
            else
            {
                // Создаем новую запись
                var device = new RehabCenter.Core.Entities.DeviceToken
                {
                    Id = Guid.NewGuid(),
                    UserId = userIdGuid,
                    Token = deviceToken,
                    Platform = platform,
                    IsActive = true,
                    LastUsedAt = DateTime.UtcNow
                };
                _context.DeviceTokens.Add(device);
            }

            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Устройство успешно зарегистрировано для пользователя {UserId}: Platform={Platform}", userId, platform);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка регистрации устройства для пользователя {UserId}", userId);
            return false;
        }
    }

    public async Task<bool> UnregisterDeviceAsync(string userId, string deviceToken, CancellationToken cancellationToken = default)
    {
        try
        {
            var userIdGuid = Guid.Parse(userId);
            var device = await _context.DeviceTokens
                .FirstOrDefaultAsync(dt => dt.Token == deviceToken && dt.UserId == userIdGuid, cancellationToken);

            if (device != null)
            {
                device.IsActive = false;
                device.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync(cancellationToken);
                _logger.LogInformation("Устройство успешно отменено для пользователя {UserId}", userId);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отмены регистрации устройства для пользователя {UserId}", userId);
            return false;
        }
    }

    #region Private Methods

    private async Task<List<DeviceTokenInfo>> GetUserDeviceTokensAsync(string userId, CancellationToken cancellationToken)
    {
        var tokens = await _context.DeviceTokens
            .Where(dt => dt.UserId == Guid.Parse(userId) && dt.IsActive)
            .ToListAsync(cancellationToken);

        return tokens.Select(t => new DeviceTokenInfo
        {
            Token = t.Token,
            Platform = t.Platform
        }).ToList();
    }

    private async Task<bool> SendPushToDeviceAsync(string deviceToken, string platform, string title, string body, Dictionary<string, object>? data, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_fcmServerKey))
        {
            _logger.LogWarning("FCM Server Key не настроен, используем локальную отправку");
            return await SendPushLocalAsync(deviceToken, platform, title, body, data, cancellationToken);
        }

        try
        {
            var client = _httpClientFactory.CreateClient("FCM");
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("key", "=" + _fcmServerKey);

            var payload = new
            {
                to = deviceToken,
                notification = new
                {
                    title = title,
                    body = body,
                    sound = "default"
                },
                data = data ?? new Dictionary<string, object>(),
                priority = "high"
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

            var response = await client.PostAsync("https://fcm.googleapis.com/fcm/send", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<JsonElement>(responseContent);

            if (result.TryGetProperty("success", out var success) && success.GetInt32() == 1)
            {
                _logger.LogInformation("Push уведомление успешно отправлено на устройство");
                return true;
            }

            _logger.LogWarning("FCM вернул ошибку: {Response}", responseContent);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки push через FCM");
            return false;
        }
    }

    private async Task<bool> SendPushLocalAsync(string deviceToken, string platform, string title, string body, Dictionary<string, object>? data, CancellationToken cancellationToken)
    {
        // Локальная отправка - логирование для разработки
        _logger.LogInformation("Push уведомление (локальная отправка): Platform={Platform}, Title={Title}, Body={Body}", platform, title, body);
        await Task.Delay(100, cancellationToken);
        return true;
    }

    #endregion

    private class DeviceTokenInfo
    {
        public string Token { get; set; } = string.Empty;
        public string Platform { get; set; } = string.Empty; // "android", "ios", "web"
    }
}

