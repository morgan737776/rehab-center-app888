namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для отправки уведомлений (Email, SMS, Телефон)
/// </summary>
public interface INotificationService
{
    Task SendEmailAsync(string to, string subject, string body, bool isHtml = true, Dictionary<string, string>? attachments = null);
    Task SendSmsAsync(string phoneNumber, string message);
    Task SendPhoneCallAsync(string phoneNumber, string message);
    Task SendTemplateEmailAsync(string to, string templateName, Dictionary<string, object> parameters);
    Task SendTemplateSmsAsync(string phoneNumber, string templateName, Dictionary<string, object> parameters);
}


