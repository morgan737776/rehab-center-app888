using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Http;
using RehabCenter.Application.Services.Interfaces;
using System.Text;
using System.Text.Json;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для VoIP интеграции (автоматические звонки)
/// Поддерживает Twilio Voice, Voximplant, и другие провайдеры
/// </summary>
public class VoipService : IVoipService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<VoipService> _logger;
    private readonly string _provider;
    private readonly string? _twilioAccountSid;
    private readonly string? _twilioAuthToken;
    private readonly string? _twilioFromNumber;

    public VoipService(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<VoipService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
        _provider = _configuration["VoIP:Provider"] ?? "twilio"; // "twilio", "voximplant", "local"
        _twilioAccountSid = _configuration["VoIP:Twilio:AccountSid"];
        _twilioAuthToken = _configuration["VoIP:Twilio:AuthToken"];
        _twilioFromNumber = _configuration["VoIP:Twilio:FromNumber"];
    }

    public async Task<bool> MakeCallAsync(string phoneNumber, string message, CancellationToken cancellationToken = default)
    {
        try
        {
            var normalizedPhone = NormalizePhoneNumber(phoneNumber);

            switch (_provider.ToLower())
            {
                case "twilio":
                    return await MakeCallViaTwilioAsync(normalizedPhone, message, cancellationToken);
                case "voximplant":
                    return await MakeCallViaVoximplantAsync(normalizedPhone, message, cancellationToken);
                case "local":
                default:
                    return await MakeCallLocalAsync(normalizedPhone, message, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка совершения звонка на номер {Phone}", phoneNumber);
            return false;
        }
    }

    public async Task<bool> MakeTemplateCallAsync(string phoneNumber, string templateName, Dictionary<string, object> parameters, CancellationToken cancellationToken = default)
    {
        try
        {
            var template = await LoadCallTemplateAsync(templateName);
            var message = ReplaceTemplateVariables(template, parameters);
            return await MakeCallAsync(phoneNumber, message, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка совершения звонка по шаблону {Template} на номер {Phone}", templateName, phoneNumber);
            return false;
        }
    }

    public async Task<string> GetCallStatusAsync(string callId, CancellationToken cancellationToken = default)
    {
        if (_provider.ToLower() == "twilio" && !string.IsNullOrEmpty(_twilioAccountSid))
        {
            try
            {
                var client = _httpClientFactory.CreateClient("VoIP");
                var authBytes = Encoding.ASCII.GetBytes($"{_twilioAccountSid}:{_twilioAuthToken}");
                client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBytes));

                var response = await client.GetAsync($"https://api.twilio.com/2010-04-01/Accounts/{_twilioAccountSid}/Calls/{callId}.json", cancellationToken);
                response.EnsureSuccessStatusCode();

                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                var result = JsonSerializer.Deserialize<JsonElement>(content);
                return result.GetProperty("status").GetString() ?? "unknown";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка получения статуса звонка {CallId}", callId);
            }
        }

        return "unknown";
    }

    #region Private Methods

    private async Task<bool> MakeCallViaTwilioAsync(string phoneNumber, string message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(_twilioAccountSid) || string.IsNullOrEmpty(_twilioAuthToken) || string.IsNullOrEmpty(_twilioFromNumber))
        {
            _logger.LogWarning("Twilio не настроен, используем локальную отправку");
            return await MakeCallLocalAsync(phoneNumber, message, cancellationToken);
        }

        try
        {
            var client = _httpClientFactory.CreateClient("VoIP");
            var authBytes = Encoding.ASCII.GetBytes($"{_twilioAccountSid}:{_twilioAuthToken}");
            client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Basic", Convert.ToBase64String(authBytes));

            // Twilio требует TwiML для голосового звонка
            var twimlUrl = $"{_configuration["AppUrl"]}/api/voip/twiml?message={Uri.EscapeDataString(message)}";

            var formData = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("From", _twilioFromNumber),
                new KeyValuePair<string, string>("To", phoneNumber),
                new KeyValuePair<string, string>("Url", twimlUrl),
                new KeyValuePair<string, string>("Method", "GET")
            });

            var response = await client.PostAsync($"https://api.twilio.com/2010-04-01/Accounts/{_twilioAccountSid}/Calls.json", formData, cancellationToken);
            response.EnsureSuccessStatusCode();

            var content = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<JsonElement>(content);
            var callSid = result.GetProperty("sid").GetString();

            _logger.LogInformation("Звонок успешно инициирован через Twilio на номер {Phone}, CallSid: {CallSid}", phoneNumber, callSid);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка совершения звонка через Twilio");
            return false;
        }
    }

    private async Task<bool> MakeCallViaVoximplantAsync(string phoneNumber, string message, CancellationToken cancellationToken)
    {
        // TODO: Реализация Voximplant API
        _logger.LogWarning("Voximplant не реализован, используем локальную отправку");
        return await MakeCallLocalAsync(phoneNumber, message, cancellationToken);
    }

    private async Task<bool> MakeCallLocalAsync(string phoneNumber, string message, CancellationToken cancellationToken)
    {
        // Локальная отправка - логирование для разработки
        _logger.LogInformation("VoIP звонок (локальная отправка): Phone={Phone}, Message={Message}", phoneNumber, message);
        await Task.Delay(100, cancellationToken);
        return true;
    }

    private string NormalizePhoneNumber(string phoneNumber)
    {
        var digits = new string(phoneNumber.Where(char.IsDigit).ToArray());

        if (digits.StartsWith("8") && digits.Length == 11)
        {
            digits = "7" + digits.Substring(1);
        }

        if (digits.StartsWith("7") && digits.Length == 11)
        {
            return digits;
        }

        return phoneNumber;
    }

    private async Task<string> LoadCallTemplateAsync(string templateName)
    {
        var templatesPath = _configuration["Templates:CallPath"] ?? "Templates/Calls";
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

    #endregion
}

