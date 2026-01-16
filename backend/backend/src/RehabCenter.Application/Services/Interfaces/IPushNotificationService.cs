namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для отправки push уведомлений
/// </summary>
public interface IPushNotificationService
{
    /// <summary>
    /// Отправка push уведомления конкретному пользователю
    /// </summary>
    Task<bool> SendPushAsync(string userId, string title, string body, Dictionary<string, object>? data = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Отправка push уведомления группе пользователей
    /// </summary>
    Task<Dictionary<string, bool>> SendPushToGroupAsync(List<string> userIds, string title, string body, Dictionary<string, object>? data = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Массовая рассылка push уведомлений
    /// </summary>
    Task<Dictionary<string, bool>> SendBroadcastPushAsync(string title, string body, Dictionary<string, object>? data = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Регистрация устройства для push уведомлений
    /// </summary>
    Task<bool> RegisterDeviceAsync(string userId, string deviceToken, string platform, CancellationToken cancellationToken = default);

    /// <summary>
    /// Отмена регистрации устройства
    /// </summary>
    Task<bool> UnregisterDeviceAsync(string userId, string deviceToken, CancellationToken cancellationToken = default);
}





