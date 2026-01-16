namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для отправки SMS уведомлений
/// </summary>
public interface ISmsService
{
    /// <summary>
    /// Отправка SMS
    /// </summary>
    Task<bool> SendSmsAsync(string phoneNumber, string message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Отправка SMS по шаблону
    /// </summary>
    Task<bool> SendTemplateSmsAsync(string phoneNumber, string templateName, Dictionary<string, object> parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// Массовая отправка SMS
    /// </summary>
    Task<Dictionary<string, bool>> SendBulkSmsAsync(Dictionary<string, string> phoneNumbersAndMessages, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверка баланса SMS провайдера
    /// </summary>
    Task<decimal> GetBalanceAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверка статуса отправки SMS
    /// </summary>
    Task<string> GetDeliveryStatusAsync(string messageId, CancellationToken cancellationToken = default);
}





