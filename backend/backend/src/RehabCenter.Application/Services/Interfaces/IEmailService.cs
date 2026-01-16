namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для отправки email уведомлений
/// </summary>
public interface IEmailService
{
    /// <summary>
    /// Отправка простого email
    /// </summary>
    Task SendEmailAsync(string to, string subject, string body, bool isHtml = true, CancellationToken cancellationToken = default);

    /// <summary>
    /// Отправка email с вложениями
    /// </summary>
    Task SendEmailWithAttachmentsAsync(string to, string subject, string body, List<EmailAttachment> attachments, bool isHtml = true, CancellationToken cancellationToken = default);

    /// <summary>
    /// Отправка email по шаблону
    /// </summary>
    Task SendTemplateEmailAsync(string to, string templateName, Dictionary<string, object> parameters, CancellationToken cancellationToken = default);

    /// <summary>
    /// Массовая отправка email
    /// </summary>
    Task SendBulkEmailAsync(List<string> recipients, string subject, string body, bool isHtml = true, CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверка настройки SMTP
    /// </summary>
    Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default);
}

public class EmailAttachment
{
    public string FileName { get; set; } = string.Empty;
    public byte[] Content { get; set; } = Array.Empty<byte>();
    public string ContentType { get; set; } = "application/octet-stream";
}





