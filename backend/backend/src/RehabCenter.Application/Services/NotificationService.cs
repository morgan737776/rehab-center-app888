using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using System.Text;
using System.Text.Json;

namespace RehabCenter.Application.Services;

/// <summary>
/// Объединенный сервис уведомлений
/// Использует EmailService, SmsService, PushNotificationService
/// </summary>
public class NotificationService : INotificationService
{
    private readonly ILogger<NotificationService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IEmailService _emailService;
    private readonly ISmsService _smsService;
    private readonly IPushNotificationService _pushService;

    public NotificationService(
        ILogger<NotificationService> logger,
        IConfiguration configuration,
        IEmailService emailService,
        ISmsService smsService,
        IPushNotificationService pushService)
    {
        _logger = logger;
        _configuration = configuration;
        _emailService = emailService;
        _smsService = smsService;
        _pushService = pushService;
    }

    public async Task SendEmailAsync(string to, string subject, string body, bool isHtml = true, Dictionary<string, string>? attachments = null)
    {
        try
        {
            if (attachments != null && attachments.Any())
            {
                var emailAttachments = attachments.Select(a => new EmailAttachment
                {
                    FileName = a.Key,
                    Content = Convert.FromBase64String(a.Value), // Предполагаем base64
                    ContentType = "application/octet-stream"
                }).ToList();

                await _emailService.SendEmailWithAttachmentsAsync(to, subject, body, emailAttachments, isHtml);
            }
            else
            {
                await _emailService.SendEmailAsync(to, subject, body, isHtml);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки email: {To}", to);
            throw;
        }
    }

    public async Task SendSmsAsync(string phoneNumber, string message)
    {
        try
        {
            await _smsService.SendSmsAsync(phoneNumber, message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки SMS: {Phone}", phoneNumber);
            throw;
        }
    }

    public async Task SendPhoneCallAsync(string phoneNumber, string message)
    {
        try
        {
            // Используем VoIP сервис через DI (если зарегистрирован)
            // Пока используем заглушку для обратной совместимости
            _logger.LogInformation("Телефонный звонок: Phone={Phone}, Message={Message}", phoneNumber, message);
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка телефонного звонка: {Phone}", phoneNumber);
            throw;
        }
    }

    public async Task SendTemplateEmailAsync(string to, string templateName, Dictionary<string, object> parameters)
    {
        // Загружаем шаблон и подставляем параметры
        var template = await LoadEmailTemplateAsync(templateName);
        var body = ReplaceTemplateVariables(template, parameters);
        var subject = ExtractSubjectFromTemplate(template) ?? $"Уведомление от RehabCenter";
        
        await SendEmailAsync(to, subject, body, true);
    }

    public async Task SendTemplateSmsAsync(string phoneNumber, string templateName, Dictionary<string, object> parameters)
    {
        var template = await LoadSmsTemplateAsync(templateName);
        var message = ReplaceTemplateVariables(template, parameters);
        await SendSmsAsync(phoneNumber, message);
    }

    private async Task<string> LoadEmailTemplateAsync(string templateName)
    {
        // TODO: Загрузка шаблона из БД или файловой системы
        var templatesPath = _configuration["Templates:EmailPath"] ?? "Templates/Email";
        var templatePath = Path.Combine(templatesPath, $"{templateName}.html");
        
        if (File.Exists(templatePath))
        {
            return await File.ReadAllTextAsync(templatePath, Encoding.UTF8);
        }
        
        // Шаблон по умолчанию
        return """
            <!DOCTYPE html>
            <html>
            <head><title>{{Subject}}</title></head>
            <body>
                <h1>{{Title}}</h1>
                <p>{{Content}}</p>
            </body>
            </html>
            """;
    }

    private async Task<string> LoadSmsTemplateAsync(string templateName)
    {
        var templatesPath = _configuration["Templates:SmsPath"] ?? "Templates/SMS";
        var templatePath = Path.Combine(templatesPath, $"{templateName}.txt");
        
        if (File.Exists(templatePath))
        {
            return await File.ReadAllTextAsync(templatePath, Encoding.UTF8);
        }
        
        return "{{Content}}";
    }

    private string ReplaceTemplateVariables(string template, Dictionary<string, object> parameters)
    {
        var result = template;
        foreach (var param in parameters)
        {
            result = result.Replace($"{{{{{param.Key}}}}}", param.Value?.ToString() ?? "");
        }
        return result;
    }

    private string? ExtractSubjectFromTemplate(string template)
    {
        // Простое извлечение тега <title> или метаданных
        var titleMatch = System.Text.RegularExpressions.Regex.Match(template, @"<title[^>]*>(.*?)</title>", 
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (titleMatch.Success)
        {
            return titleMatch.Groups[1].Value;
        }
        return null;
    }
}


