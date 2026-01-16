using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace RehabCenter.Application.Services;

/// <summary>
/// Реализация сервиса для проверки цифровых подписей с использованием ГОСТ криптографии (CryptoPro)
/// Поддерживает форматы CAdES-BES и CAdES-X Long Type 1 (для интеграции с ЕГИСЗ)
/// 
/// Примечание: Для полной реализации требуется:
/// 1. Библиотека CryptoPro .NET или работа через CryptoPro CSP командную строку
/// 2. Настроенный OCSP сервер для проверки отзыва сертификатов
/// 3. Корневые сертификаты удостоверяющих центров (УЦ)
/// </summary>
public class CryptoProValidationService : ICryptoProValidationService
{
    private readonly ILogger<CryptoProValidationService> _logger;
    private readonly IConfiguration? _configuration;
    private readonly OcspClient? _ocspClient;
    private readonly bool _useCryptoProCSP;
    private readonly string? _cryptoProCspPath;
    private readonly string? _ocspUrl;
    private readonly bool _skipOcspValidation;

    public CryptoProValidationService(
        ILogger<CryptoProValidationService> logger,
        ILoggerFactory loggerFactory,
        IConfiguration? configuration = null,
        OcspClient? ocspClient = null)
    {
        _logger = logger;
        _configuration = configuration;
        _ocspClient = ocspClient;
        
        // Настройки из конфигурации
        _useCryptoProCSP = _configuration?.GetValue<bool>("CryptoPro:UseCSP", false) ?? false;
        _cryptoProCspPath = _configuration?["CryptoPro:CspPath"];
        _ocspUrl = _configuration?["CryptoPro:OcspUrl"];
        _skipOcspValidation = _configuration?.GetValue<bool>("CryptoPro:SkipOcspValidation", false) ?? false;

        // Инициализируем OCSP клиент, если не передан извне
        if (_ocspClient == null && !_skipOcspValidation && !string.IsNullOrEmpty(_ocspUrl))
        {
            var httpClientFactory = configuration?.GetSection("CryptoPro:HttpClient")?.Get<HttpClientOptions>();
            var httpClient = httpClientFactory != null ? CreateHttpClient(httpClientFactory) : new HttpClient();
            
            var ocspLogger = loggerFactory.CreateLogger<OcspClient>();
            _ocspClient = new OcspClient(
                ocspLogger,
                httpClient,
                _ocspUrl,
                _configuration?.GetValue<int>("CryptoPro:OcspTimeoutSeconds", 30) ?? 30,
                _configuration?.GetValue<bool>("CryptoPro:OcspSkipSslValidation", false) ?? false);
        }
    }

    private HttpClient CreateHttpClient(HttpClientOptions options)
    {
        var handler = new HttpClientHandler();
        
        if (options.SkipSslValidation)
        {
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
        }
        
        var httpClient = new HttpClient(handler);
        httpClient.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        
        return httpClient;
    }

    private class HttpClientOptions
    {
        public int TimeoutSeconds { get; set; } = 30;
        public bool SkipSslValidation { get; set; } = false;
    }

    public async Task<CryptoProValidationResult> ValidateSignatureAsync(
        byte[] documentData,
        byte[] signature,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Начало проверки цифровой подписи (размер документа: {DocumentSize}, размер подписи: {SignatureSize})", 
                documentData.Length, signature.Length);

            var result = new CryptoProValidationResult
            {
                IsValid = false,
                SignatureFormat = "CAdES"
            };

            // 1. Определяем формат подписи (CAdES-BES или CAdES-X Long Type 1)
            // CAdES-X Long Type 1 содержит OCSP ответы и метки времени
            var signatureFormat = DetectSignatureFormat(signature);
            result.SignatureFormat = signatureFormat;

            // 2. Извлекаем сертификат подписанта из подписи
            var certificate = await ExtractCertificateFromSignatureAsync(signature, cancellationToken);
            if (certificate == null)
            {
                result.ErrorMessage = "Не удалось извлечь сертификат подписанта из подписи";
                _logger.LogWarning(result.ErrorMessage);
                return result;
            }

            // 3. Получаем информацию о подписанте
            result.SignerInfo = await GetSignerInfoFromCertificateAsync(certificate, cancellationToken);

            // 4. Извлекаем подписанные данные и метку времени из подписи
            var (signedData, signingTime) = await ExtractSignedDataAndTimeAsync(signature, cancellationToken);
            
            if (signingTime.HasValue)
            {
                result.SigningTime = signingTime;
            }

            // 5. Проверяем сертификат (валидность, срок действия, отзыв)
            result.CertificateValidation = await ValidateCertificateAsync(certificate, !_skipOcspValidation, cancellationToken);
            
            if (!result.CertificateValidation.IsValid)
            {
                result.ErrorMessage = $"Сертификат невалиден: {result.CertificateValidation.ErrorMessage}";
                _logger.LogWarning(result.ErrorMessage);
                return result;
            }

            if (result.CertificateValidation.IsRevoked)
            {
                result.ErrorMessage = "Сертификат отозван";
                _logger.LogWarning(result.ErrorMessage);
                return result;
            }

            // 6. Проверяем цифровую подпись
            if (_useCryptoProCSP && !string.IsNullOrEmpty(_cryptoProCspPath))
            {
                // Используем CryptoPro CSP для проверки подписи
                result.IsValid = await ValidateSignatureWithCryptoProCSPAsync(documentData, signature, cancellationToken);
            }
            else
            {
                // Базовая проверка подписи через стандартные библиотеки .NET
                // Примечание: Для полноценной проверки ГОСТ подписей требуется CryptoPro
                result.IsValid = await ValidateSignatureBasicAsync(documentData, signature, certificate, cancellationToken);
                if (!result.IsValid)
                {
                    result.ErrorMessage = "Не удалось проверить подпись. Требуется CryptoPro CSP для проверки ГОСТ подписей";
                    _logger.LogWarning(result.ErrorMessage);
                }
            }

            if (result.IsValid)
            {
                _logger.LogInformation("Цифровая подпись успешно проверена. Подписант: {SignerName}, Время подписания: {SigningTime}", 
                    result.SignerInfo?.FullName, result.SigningTime);
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке цифровой подписи");
            return new CryptoProValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Ошибка при проверке подписи: {ex.Message}"
            };
        }
    }

    public async Task<CryptoProValidationResult> ValidateSignatureByHashAsync(
        byte[] documentHash,
        byte[] signature,
        CancellationToken cancellationToken = default)
    {
        // Для проверки по хэшу требуется дополнительная логика
        // В данном случае используем обычную проверку, так как CAdES содержит подписанные данные
        _logger.LogInformation("Проверка подписи по хэшу документа (размер хэша: {HashSize})", documentHash.Length);
        
        // Извлекаем подписанные данные из подписи и проверяем хэш
        var (signedData, _) = await ExtractSignedDataAndTimeAsync(signature, default);
        
        // Вычисляем хэш извлеченных данных и сравниваем
        // Примечание: Для ГОСТ требуется специальная функция хэширования (GOST R 34.11)
        return await ValidateSignatureAsync(signedData ?? documentHash, signature, default);
    }

    public async Task<CertificateValidationResult> ValidateCertificateAsync(
        byte[] certificate,
        bool checkRevocation = true,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var result = new CertificateValidationResult
            {
                IsValid = false
            };

            // Парсим сертификат
            X509Certificate2? x509Certificate = null;
            try
            {
                x509Certificate = new X509Certificate2(certificate);
            }
            catch (Exception ex)
            {
                result.ErrorMessage = $"Ошибка парсинга сертификата: {ex.Message}";
                _logger.LogWarning(result.ErrorMessage);
                return result;
            }

            result.CertificateSerialNumber = x509Certificate.SerialNumber;
            result.Issuer = x509Certificate.Issuer;
            result.Subject = x509Certificate.Subject;
            result.ValidFrom = x509Certificate.NotBefore;
            result.ValidTo = x509Certificate.NotAfter;

            // Проверяем срок действия
            var now = DateTime.UtcNow;
            if (now < x509Certificate.NotBefore || now > x509Certificate.NotAfter)
            {
                result.ErrorMessage = $"Сертификат недействителен: срок действия истек или еще не наступил (действителен с {x509Certificate.NotBefore:dd.MM.yyyy} по {x509Certificate.NotAfter:dd.MM.yyyy})";
                _logger.LogWarning(result.ErrorMessage);
                return result;
            }

            // Проверяем отзыв через OCSP (если требуется и настроен OCSP сервер)
            if (checkRevocation && !string.IsNullOrEmpty(_ocspUrl))
            {
                result.IsRevoked = await CheckCertificateRevocationViaOcspAsync(x509Certificate, cancellationToken);
                if (result.IsRevoked)
                {
                    result.ErrorMessage = "Сертификат отозван через OCSP";
                    _logger.LogWarning(result.ErrorMessage);
                    return result;
                }
            }
            else if (checkRevocation)
            {
                _logger.LogWarning("OCSP сервер не настроен, проверка отзыва сертификата пропущена");
            }

            result.IsValid = true;
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке сертификата");
            return new CertificateValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Ошибка при проверке сертификата: {ex.Message}"
            };
        }
    }

    public async Task<SignerInfo?> GetSignerInfoAsync(
        byte[] signature,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var certificate = await ExtractCertificateFromSignatureAsync(signature, cancellationToken);
            if (certificate == null)
            {
                return null;
            }

            return await GetSignerInfoFromCertificateAsync(certificate, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при извлечении информации о подписанте");
            return null;
        }
    }

    #region Private Methods

    private string DetectSignatureFormat(byte[] signature)
    {
        // Базовая эвристика для определения формата подписи
        // CAdES-X Long Type 1 содержит OCSP ответы и метки времени
        var signatureString = Encoding.UTF8.GetString(signature);
        
        if (signatureString.Contains("OCSP") || signatureString.Contains("TimeStamp"))
        {
            return "CAdES-X Long Type 1";
        }
        
        return "CAdES-BES";
    }

    private async Task<byte[]?> ExtractCertificateFromSignatureAsync(byte[] signature, CancellationToken cancellationToken)
    {
        try
        {
            // Извлечение сертификата из подписи CAdES
            // В реальной реализации требуется парсинг ASN.1 структуры CAdES
            
            // Базовая реализация: пытаемся найти сертификат в формате X.509
            // Примечание: Для полноценной реализации требуется библиотека для работы с CAdES
            // Например: BouncyCastle.Cryptography или CryptoPro .NET
            
            // Временная заглушка: возвращаем null, требуется полная реализация
            _logger.LogWarning("Извлечение сертификата из подписи: требуется полная реализация с использованием библиотеки для работы с CAdES");
            
            await Task.CompletedTask;
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при извлечении сертификата из подписи");
            return null;
        }
    }

    private async Task<(byte[]? signedData, DateTime? signingTime)> ExtractSignedDataAndTimeAsync(
        byte[] signature,
        CancellationToken cancellationToken)
    {
        try
        {
            // Извлечение подписанных данных и метки времени из подписи CAdES
            // В реальной реализации требуется парсинг ASN.1 структуры CAdES
            
            await Task.CompletedTask;
            return (null, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при извлечении данных из подписи");
            return (null, null);
        }
    }

    private async Task<SignerInfo?> GetSignerInfoFromCertificateAsync(
        byte[] certificate,
        CancellationToken cancellationToken)
    {
        try
        {
            var x509Certificate = new X509Certificate2(certificate);
            
            // Парсим информацию о подписанте из сертификата
            var subject = x509Certificate.Subject;
            var issuer = x509Certificate.Issuer;
            
            // Извлекаем CN (Common Name), O (Organization), OU (Organizational Unit) из Subject
            var subjectParts = ParseCertificateDN(subject);
            var issuerParts = ParseCertificateDN(issuer);
            
            var signerInfo = new SignerInfo
            {
                FullName = subjectParts.GetValueOrDefault("CN"),
                Organization = subjectParts.GetValueOrDefault("O") ?? issuerParts.GetValueOrDefault("O"),
                Position = subjectParts.GetValueOrDefault("OU"),
                Email = subjectParts.GetValueOrDefault("E") ?? subjectParts.GetValueOrDefault("EMAIL"),
                Certificate = certificate
            };

            // Попытка извлечь OID из расширений сертификата
            // OID может быть в Subject Alternative Name или в специальном расширении
            signerInfo.Oid = ExtractOidFromCertificate(x509Certificate);

            await Task.CompletedTask;
            return signerInfo;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при извлечении информации о подписанте из сертификата");
            return null;
        }
    }

    private Dictionary<string, string> ParseCertificateDN(string distinguishedName)
    {
        var result = new Dictionary<string, string>();
        
        var parts = distinguishedName.Split(',');
        foreach (var part in parts)
        {
            var trimmed = part.Trim();
            var index = trimmed.IndexOf('=');
            if (index > 0 && index < trimmed.Length - 1)
            {
                var key = trimmed.Substring(0, index).Trim();
                var value = trimmed.Substring(index + 1).Trim();
                result[key] = value;
            }
        }
        
        return result;
    }

    private string? ExtractOidFromCertificate(X509Certificate2 certificate)
    {
        try
        {
            // Попытка извлечь OID из расширений сертификата
            // OID может быть в различных расширениях, например:
            // - Subject Alternative Name
            // - Custom extension для ФРМР
            // - Private extension
            
            // Временная заглушка: требуется полная реализация
            return null;
        }
        catch
        {
            return null;
        }
    }

    private async Task<bool> ValidateSignatureWithCryptoProCSPAsync(
        byte[] documentData,
        byte[] signature,
        CancellationToken cancellationToken)
    {
        try
        {
            // Реализация проверки подписи через CryptoPro CSP
            // Требуется вызов командной строки CryptoPro CSP или использование библиотеки CryptoPro .NET
            
            // Пример команды для CryptoPro CSP:
            // cryptcp -verify -f <путь_к_файлу_подписи> <путь_к_файлу_данных>
            
            // Временная заглушка: требуется полная реализация
            _logger.LogWarning("Проверка подписи через CryptoPro CSP: требуется полная реализация");
            
            await Task.CompletedTask;
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке подписи через CryptoPro CSP");
            return false;
        }
    }

    private async Task<bool> ValidateSignatureBasicAsync(
        byte[] documentData,
        byte[] signature,
        byte[] certificate,
        CancellationToken cancellationToken)
    {
        try
        {
            // Базовая проверка подписи через стандартные библиотеки .NET
            // Примечание: Для полноценной проверки ГОСТ подписей требуется CryptoPro
            
            var x509Certificate = new X509Certificate2(certificate);
            
            // Временная заглушка: стандартные библиотеки .NET не поддерживают ГОСТ подписи
            // Требуется CryptoPro для проверки ГОСТ подписей
            _logger.LogWarning("Базовая проверка подписи: стандартные библиотеки .NET не поддерживают ГОСТ подписи, требуется CryptoPro");
            
            await Task.CompletedTask;
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при базовой проверке подписи");
            return false;
        }
    }

    private async Task<bool> CheckCertificateRevocationViaOcspAsync(
        X509Certificate2 certificate,
        CancellationToken cancellationToken)
    {
        try
        {
            if (_skipOcspValidation)
            {
                _logger.LogInformation("Проверка отзыва через OCSP пропущена (SkipOcspValidation = true)");
                return false;
            }

            if (_ocspClient == null)
            {
                if (string.IsNullOrEmpty(_ocspUrl))
                {
                    _logger.LogWarning("OCSP клиент не инициализирован и OCSP URL не настроен, проверка отзыва пропущена");
                }
                else
                {
                    _logger.LogWarning("OCSP клиент не инициализирован, проверка отзыва пропущена");
                }
                return false;
            }

            // Получаем сертификат издателя (если доступен)
            X509Certificate2? issuerCertificate = null;
            try
            {
                // Попытка получить сертификат издателя из цепочки сертификатов
                // В реальной реализации может потребоваться загрузка из хранилища сертификатов
                // Для ГОСТ сертификатов может потребоваться специальная обработка
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Не удалось получить сертификат издателя для OCSP проверки");
            }

            // Проверяем отзыв через OCSP
            var ocspResult = await _ocspClient.CheckCertificateRevocationAsync(
                certificate,
                issuerCertificate,
                cancellationToken);

            if (!string.IsNullOrEmpty(ocspResult.ErrorMessage))
            {
                _logger.LogWarning("Ошибка при проверке отзыва через OCSP: {ErrorMessage}", ocspResult.ErrorMessage);
                // В случае ошибки считаем, что сертификат не отозван (fail-open)
                // Для строгой политики можно вернуть true (fail-close)
                return false;
            }

            if (ocspResult.Status == OcspCertificateStatus.Unknown)
            {
                _logger.LogWarning("Статус сертификата неизвестен (OCSP вернул Unknown)");
                // В случае Unknown считаем, что сертификат не отозван
                // Для строгой политики можно вернуть true (fail-close)
                return false;
            }

            if (ocspResult.IsRevoked)
            {
                _logger.LogWarning("Сертификат отозван через OCSP (серийный номер: {SerialNumber}, отозван: {RevokedAt})",
                    certificate.SerialNumber, ocspResult.RevokedAt);
                return true;
            }

            _logger.LogInformation("Сертификат не отозван (OCSP статус: {Status}, проверено: {CheckedAt})",
                ocspResult.Status, ocspResult.CheckedAt);

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке отзыва через OCSP");
            // В случае ошибки считаем, что сертификат не отозван (fail-open)
            // Для строгой политики можно вернуть true (fail-close)
            return false;
        }
    }

    #endregion
}

