using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Http;
using MimeKit;
using RehabCenter.Application.Services.Interfaces;
using System.Text;
using System.Text.Json;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для отправки email уведомлений
/// Поддерживает SMTP, SendGrid, Mailgun
/// Реализует оба интерфейса для обратной совместимости
/// </summary>
public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _provider;
    private readonly string? _sendGridApiKey;
    private readonly string? _mailgunApiKey;
    private readonly string? _mailgunDomain;

    public EmailService(
        IConfiguration configuration,
        ILogger<EmailService> logger,
        IHttpClientFactory httpClientFactory)
    {
        _configuration = configuration;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _provider = _configuration["Email:Provider"] ?? "smtp"; // "smtp", "sendgrid", "mailgun"
        _sendGridApiKey = _configuration["Email:SendGrid:ApiKey"];
        _mailgunApiKey = _configuration["Email:Mailgun:ApiKey"];
        _mailgunDomain = _configuration["Email:Mailgun:Domain"];
    }

    public async Task SendEmailAsync(string to, string subject, string body, bool isHtml = true, CancellationToken cancellationToken = default)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("RehabCenter Manager", _configuration["Email:From"] ?? "noreply@rehabcenter.com"));
            message.To.Add(new MailboxAddress("", to));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder();
            if (isHtml)
                bodyBuilder.HtmlBody = body;
            else
                bodyBuilder.TextBody = body;

            message.Body = bodyBuilder.ToMessageBody();

            await SendEmailAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки email на {To}", to);
            throw;
        }
    }

    public async Task SendEmailWithAttachmentsAsync(string to, string subject, string body, List<EmailAttachment> attachments, bool isHtml = true, CancellationToken cancellationToken = default)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("RehabCenter Manager", _configuration["Email:From"] ?? "noreply@rehabcenter.com"));
            message.To.Add(new MailboxAddress("", to));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder();
            if (isHtml)
                bodyBuilder.HtmlBody = body;
            else
                bodyBuilder.TextBody = body;

            foreach (var attachment in attachments)
            {
                bodyBuilder.Attachments.Add(attachment.FileName, attachment.Content, ContentType.Parse(attachment.ContentType));
            }

            message.Body = bodyBuilder.ToMessageBody();

            await SendEmailAsync(message, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки email с вложениями на {To}", to);
            throw;
        }
    }

    public async Task SendTemplateEmailAsync(string to, string templateName, Dictionary<string, object> parameters, CancellationToken cancellationToken = default)
    {
        try
        {
            var template = await LoadEmailTemplateAsync(templateName);
            var body = ReplaceTemplateVariables(template, parameters);
            var subject = ExtractSubjectFromTemplate(template) ?? $"Уведомление от RehabCenter";
            await SendEmailAsync(to, subject, body, true, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки email по шаблону {Template} на {To}", templateName, to);
            throw;
        }
    }

    public async Task SendBulkEmailAsync(List<string> recipients, string subject, string body, bool isHtml = true, CancellationToken cancellationToken = default)
    {
        var tasks = recipients.Select(recipient => SendEmailAsync(recipient, subject, body, isHtml, cancellationToken));
        await Task.WhenAll(tasks);
    }

    public async Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var smtpHost = _configuration["Email:SmtpHost"];
            if (string.IsNullOrEmpty(smtpHost))
                return false;

            var smtpPort = _configuration.GetValue<int>("Email:SmtpPort", 587);
            using var client = new SmtpClient();
            await client.ConnectAsync(smtpHost, smtpPort, SecureSocketOptions.StartTls, cancellationToken);
            
            var smtpUser = _configuration["Email:SmtpUser"];
            var smtpPassword = _configuration["Email:SmtpPassword"];
            if (!string.IsNullOrEmpty(smtpUser) && !string.IsNullOrEmpty(smtpPassword))
            {
                await client.AuthenticateAsync(smtpUser, smtpPassword, cancellationToken);
            }

            await client.DisconnectAsync(true, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка проверки подключения SMTP");
            return false;
        }
    }

    // Старые методы для обратной совместимости
    public async Task SendAppointmentReminderAsync(string email, string patientName, DateTime appointmentTime, string serviceName)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("RehabCenter Manager", _configuration["Email:From"] ?? "noreply@rehabcenter.com"));
            message.To.Add(new MailboxAddress(patientName, email));
            message.Subject = "Напоминание о назначении";

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = $@"
                    <h2>Напоминание о назначении</h2>
                    <p>Уважаемый(ая) {patientName},</p>
                    <p>Напоминаем, что у Вас назначена процедура <strong>{serviceName}</strong> на {appointmentTime:dd.MM.yyyy HH:mm}.</p>
                    <p>Пожалуйста, приходите вовремя.</p>
                    <p>С уважением,<br>RehabCenter Manager</p>
                "
            };

            message.Body = bodyBuilder.ToMessageBody();

            await SendEmailAsync(message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send appointment reminder to {Email}", email);
            throw;
        }
    }

    public async Task SendPasswordResetAsync(string email, string resetToken)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("RehabCenter Manager", _configuration["Email:From"] ?? "noreply@rehabcenter.com"));
            message.To.Add(new MailboxAddress("", email));
            message.Subject = "Сброс пароля";

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = $@"
                    <h2>Сброс пароля</h2>
                    <p>Для сброса пароля перейдите по ссылке:</p>
                    <p><a href=""{_configuration["AppUrl"]}/reset-password?token={resetToken}"">Сбросить пароль</a></p>
                    <p>Ссылка действительна в течение 1 часа.</p>
                    <p>Если вы не запрашивали сброс пароля, проигнорируйте это письмо.</p>
                "
            };

            message.Body = bodyBuilder.ToMessageBody();

            await SendEmailAsync(message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send password reset email to {Email}", email);
            throw;
        }
    }

    public async Task SendWelcomeEmailAsync(string email, string userName)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("RehabCenter Manager", _configuration["Email:From"] ?? "noreply@rehabcenter.com"));
            message.To.Add(new MailboxAddress(userName, email));
            message.Subject = "Добро пожаловать в RehabCenter Manager";

            var bodyBuilder = new BodyBuilder
            {
                HtmlBody = $@"
                    <h2>Добро пожаловать, {userName}!</h2>
                    <p>Ваш аккаунт был успешно создан в системе RehabCenter Manager.</p>
                    <p>Теперь вы можете войти в систему и начать работу.</p>
                    <p>С уважением,<br>Команда RehabCenter Manager</p>
                "
            };

            message.Body = bodyBuilder.ToMessageBody();

            await SendEmailAsync(message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send welcome email to {Email}", email);
            throw;
        }
    }

    private async Task SendEmailAsync(MimeMessage message, CancellationToken cancellationToken = default)
    {
        switch (_provider.ToLower())
        {
            case "sendgrid":
                await SendViaSendGridAsync(message, cancellationToken);
                break;
            case "mailgun":
                await SendViaMailgunAsync(message, cancellationToken);
                break;
            case "smtp":
            default:
                await SendViaSmtpAsync(message, cancellationToken);
                break;
        }
    }

    private async Task SendViaSmtpAsync(MimeMessage message, CancellationToken cancellationToken)
    {
        var smtpHost = _configuration["Email:SmtpHost"];
        var smtpPort = _configuration.GetValue<int>("Email:SmtpPort", 587);
        var smtpUser = _configuration["Email:SmtpUser"];
        var smtpPassword = _configuration["Email:SmtpPassword"];

        if (string.IsNullOrEmpty(smtpHost))
        {
            _logger.LogWarning("SMTP настройки не заданы. Email будет отправлен на: {To}", message.To.ToString());
            return;
        }

        using var client = new SmtpClient();
        await client.ConnectAsync(smtpHost, smtpPort, SecureSocketOptions.StartTls, cancellationToken);
        
        if (!string.IsNullOrEmpty(smtpUser) && !string.IsNullOrEmpty(smtpPassword))
        {
            await client.AuthenticateAsync(smtpUser, smtpPassword, cancellationToken);
        }

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);

        _logger.LogInformation("Email успешно отправлен на {To}", message.To.ToString());
    }

    private async Task SendViaSendGridAsync(MimeMessage message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_sendGridApiKey))
        {
            _logger.LogWarning("SendGrid API ключ не настроен, используем SMTP");
            await SendViaSmtpAsync(message, cancellationToken);
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("Email");
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {_sendGridApiKey}");

            var to = message.To.Mailboxes.FirstOrDefault()?.Address ?? "";
            var from = message.From.Mailboxes.FirstOrDefault()?.Address ?? _configuration["Email:From"] ?? "noreply@rehabcenter.com";

            string htmlContent = "";
            string textContent = "";
            
            if (message.Body is TextPart textPart)
            {
                if (textPart.IsHtml)
                    htmlContent = textPart.Text;
                else
                    textContent = textPart.Text;
            }
            else if (message.Body is Multipart multipart)
            {
                foreach (var part in multipart)
                {
                    if (part is TextPart tp)
                    {
                        if (tp.IsHtml)
                            htmlContent = tp.Text;
                        else
                            textContent = tp.Text;
                    }
                }
            }

            var requestBody = new
            {
                personalizations = new[]
                {
                    new
                    {
                        to = new[] { new { email = to } },
                        subject = message.Subject
                    }
                },
                from = new { email = from },
                content = new[]
                {
                    !string.IsNullOrEmpty(htmlContent) ? new { type = "text/html", value = htmlContent } : null,
                    !string.IsNullOrEmpty(textContent) ? new { type = "text/plain", value = textContent } : null
                }.Where(c => c != null).ToArray()
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await client.PostAsync("https://api.sendgrid.com/v3/mail/send", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            _logger.LogInformation("Email успешно отправлен через SendGrid на {To}", to);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки email через SendGrid, используем SMTP");
            await SendViaSmtpAsync(message, cancellationToken);
        }
    }

    private async Task SendViaMailgunAsync(MimeMessage message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_mailgunApiKey) || string.IsNullOrEmpty(_mailgunDomain))
        {
            _logger.LogWarning("Mailgun не настроен, используем SMTP");
            await SendViaSmtpAsync(message, cancellationToken);
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient("Email");
            var authBytes = Encoding.ASCII.GetBytes($"api:{_mailgunApiKey}");
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBytes));

            var to = message.To.Mailboxes.FirstOrDefault()?.Address ?? "";
            var from = message.From.Mailboxes.FirstOrDefault()?.Address ?? _configuration["Email:From"] ?? "noreply@rehabcenter.com";

            string htmlContent = "";
            string textContent = "";
            
            if (message.Body is TextPart textPart)
            {
                if (textPart.IsHtml)
                    htmlContent = textPart.Text;
                else
                    textContent = textPart.Text;
            }
            else if (message.Body is Multipart multipart)
            {
                foreach (var part in multipart)
                {
                    if (part is TextPart tp)
                    {
                        if (tp.IsHtml)
                            htmlContent = tp.Text;
                        else
                            textContent = tp.Text;
                    }
                }
            }

            var formData = new MultipartFormDataContent
            {
                { new StringContent(from), "from" },
                { new StringContent(to), "to" },
                { new StringContent(message.Subject), "subject" }
            };

            if (!string.IsNullOrEmpty(htmlContent))
                formData.Add(new StringContent(htmlContent), "html");
            if (!string.IsNullOrEmpty(textContent))
                formData.Add(new StringContent(textContent), "text");

            var response = await client.PostAsync($"https://api.mailgun.net/v3/{_mailgunDomain}/messages", formData, cancellationToken);
            response.EnsureSuccessStatusCode();

            _logger.LogInformation("Email успешно отправлен через Mailgun на {To}", to);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки email через Mailgun, используем SMTP");
            await SendViaSmtpAsync(message, cancellationToken);
        }
    }

    private async Task<string> LoadEmailTemplateAsync(string templateName)
    {
        var templatesPath = _configuration["Templates:EmailPath"] ?? "Templates/Email";
        var templatePath = Path.Combine(templatesPath, $"{templateName}.html");

        if (File.Exists(templatePath))
        {
            return await File.ReadAllTextAsync(templatePath, System.Text.Encoding.UTF8);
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
        var match = System.Text.RegularExpressions.Regex.Match(template, @"<title>(.*?)</title>", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return match.Success ? match.Groups[1].Value : null;
    }
}
