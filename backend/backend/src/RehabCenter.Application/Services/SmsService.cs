using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Http;
using RehabCenter.Application.Services.Interfaces;
using System.Text;
using System.Text.Json;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для отправки SMS уведомлений
/// Поддерживает SMS.ru и другие провайдеры
/// </summary>
public class SmsService : ISmsService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<SmsService> _logger;
    private readonly string _provider;
    private readonly string? _smsRuApiId;
    private readonly string? _twilioAccountSid;
    private readonly string? _twilioAuthToken;
    private readonly string? _twilioFromNumber;

    public SmsService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<SmsService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
        _provider = _configuration["SMS:Provider"] ?? "smsru"; // "smsru", "twilio", "local"
        _smsRuApiId = _configuration["SMS:SmsRu:ApiId"];
        _twilioAccountSid = _configuration["SMS:Twilio:AccountSid"];
        _twilioAuthToken = _configuration["SMS:Twilio:AuthToken"];
        _twilioFromNumber = _configuration["SMS:Twilio:FromNumber"];
    }

    public async Task<bool> SendSmsAsync(string phoneNumber, string message, CancellationToken cancellationToken = default)
    {
        try
        {
            // Нормализуем номер телефона
            var normalizedPhone = NormalizePhoneNumber(phoneNumber);

            switch (_provider.ToLower())
            {
                case "smsru":
                    return await SendViaSmsRuAsync(normalizedPhone, message, cancellationToken);
                case "twilio":
                    return await SendViaTwilioAsync(normalizedPhone, message, cancellationToken);
                case "local":
                default:
                    return await SendViaLocalAsync(normalizedPhone, message, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки SMS на номер {Phone}", phoneNumber);
            return false;
        }
    }

    public async Task<bool> SendTemplateSmsAsync(string phoneNumber, string templateName, Dictionary<string, object> parameters, CancellationToken cancellationToken = default)
    {
        try
        {
            var template = await LoadSmsTemplateAsync(templateName);
            var message = ReplaceTemplateVariables(template, parameters);
            return await SendSmsAsync(phoneNumber, message, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки SMS по шаблону {Template} на номер {Phone}", templateName, phoneNumber);
            return false;
        }
    }

    public async Task<Dictionary<string, bool>> SendBulkSmsAsync(Dictionary<string, string> phoneNumbersAndMessages, CancellationToken cancellationToken = default)
    {
        var results = new Dictionary<string, bool>();

        foreach (var kvp in phoneNumbersAndMessages)
        {
            var success = await SendSmsAsync(kvp.Key, kvp.Value, cancellationToken);
            results[kvp.Key] = success;
        }

        return results;
    }

    public async Task<decimal> GetBalanceAsync(CancellationToken cancellationToken = default)
    {
        if (_provider.ToLower() == "smsru" && !string.IsNullOrEmpty(_smsRuApiId))
        {
            try
            {
                var client = _httpClientFactory.CreateClient("SMS");
                var response = await client.GetAsync($"https://sms.ru/my/balance?api_id={_smsRuApiId}", cancellationToken);
                response.EnsureSuccessStatusCode();
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                // Парсинг ответа SMS.ru
                var lines = content.Split('\n');
                if (lines.Length > 0 && decimal.TryParse(lines[0], out var balance))
                    return balance;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка получения баланса SMS.ru");
            }
        }

        return 0;
    }

    public async Task<string> GetDeliveryStatusAsync(string messageId, CancellationToken cancellationToken = default)
    {
        if (_provider.ToLower() == "smsru" && !string.IsNullOrEmpty(_smsRuApiId))
        {
            try
            {
                var client = _httpClientFactory.CreateClient("SMS");
                var response = await client.GetAsync($"https://sms.ru/sms/status?api_id={_smsRuApiId}&sms_id={messageId}", cancellationToken);
                response.EnsureSuccessStatusCode();
                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                return content;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка получения статуса SMS {MessageId}", messageId);
            }
        }

        return "unknown";
    }

    #region Private Methods

    private async Task<bool> SendViaSmsRuAsync(string phoneNumber, string message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_smsRuApiId))
        {
            _logger.LogWarning("SMS.ru API ID не настроен, используем локальную отправку");
            return await SendViaLocalAsync(phoneNumber, message, cancellationToken);
        }

        try
        {
            var client = _httpClientFactory.CreateClient("SMS");
            var url = $"https://sms.ru/sms/send?api_id={_smsRuApiId}&to={phoneNumber}&msg={Uri.EscapeDataString(message)}&json=1";
            
            var response = await client.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<JsonElement>(content);

            if (result.TryGetProperty("status", out var status) && status.GetString() == "OK")
            {
                _logger.LogInformation("SMS успешно отправлено через SMS.ru на номер {Phone}", phoneNumber);
                return true;
            }

            _logger.LogWarning("SMS.ru вернул ошибку: {Response}", content);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки SMS через SMS.ru");
            return false;
        }
    }

    private async Task<bool> SendViaTwilioAsync(string phoneNumber, string message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_twilioAccountSid) || string.IsNullOrEmpty(_twilioAuthToken) || string.IsNullOrEmpty(_twilioFromNumber))
        {
            _logger.LogWarning("Twilio не настроен, используем локальную отправку");
            return await SendViaLocalAsync(phoneNumber, message, cancellationToken);
        }

        try
        {
            var client = _httpClientFactory.CreateClient("SMS");
            var authBytes = Encoding.ASCII.GetBytes($"{_twilioAccountSid}:{_twilioAuthToken}");
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBytes));

            var content = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("From", _twilioFromNumber),
                new KeyValuePair<string, string>("To", phoneNumber),
                new KeyValuePair<string, string>("Body", message)
            });

            var response = await client.PostAsync($"https://api.twilio.com/2010-04-01/Accounts/{_twilioAccountSid}/Messages.json", content, cancellationToken);
            response.EnsureSuccessStatusCode();

            _logger.LogInformation("SMS успешно отправлено через Twilio на номер {Phone}", phoneNumber);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка отправки SMS через Twilio");
            return false;
        }
    }

    private async Task<bool> SendViaLocalAsync(string phoneNumber, string message, CancellationToken cancellationToken)
    {
        // Локальная отправка - логирование для разработки
        _logger.LogInformation("SMS (локальная отправка): Phone={Phone}, Message={Message}", phoneNumber, message);
        await Task.Delay(100, cancellationToken); // Имитация задержки
        return true;
    }

    private string NormalizePhoneNumber(string phoneNumber)
    {
        // Удаляем все символы кроме цифр
        var digits = new string(phoneNumber.Where(char.IsDigit).ToArray());

        // Если номер начинается с 8, заменяем на 7
        if (digits.StartsWith("8") && digits.Length == 11)
        {
            digits = "7" + digits.Substring(1);
        }

        // Если номер начинается с +7, оставляем как есть
        if (digits.StartsWith("7") && digits.Length == 11)
        {
            return digits;
        }

        return phoneNumber; // Возвращаем как есть, если не удалось нормализовать
    }

    private async Task<string> LoadSmsTemplateAsync(string templateName)
    {
        var templatesPath = _configuration["Templates:SmsPath"] ?? "Templates/SMS";
        var templatePath = Path.Combine(templatesPath, $"{templateName}.txt");

        if (File.Exists(templatePath))
        {
            return await File.ReadAllTextAsync(templatePath, Encoding.UTF8);
        }

        // Шаблон по умолчанию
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

    #endregion
}

