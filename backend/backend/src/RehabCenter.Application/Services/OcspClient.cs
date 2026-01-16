using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace RehabCenter.Application.Services;

/// <summary>
/// Клиент для проверки отзыва сертификатов через OCSP (Online Certificate Status Protocol)
/// Поддерживает ГОСТ сертификаты и стандартные X.509 сертификаты
/// </summary>
public class OcspClient
{
    private readonly ILogger<OcspClient> _logger;
    private readonly HttpClient? _httpClient;
    private readonly string? _ocspUrl;
    private readonly int _timeoutSeconds;
    private readonly bool _skipSslValidation;

    public OcspClient(
        ILogger<OcspClient> logger,
        HttpClient? httpClient = null,
        string? ocspUrl = null,
        int timeoutSeconds = 30,
        bool skipSslValidation = false)
    {
        _logger = logger;
        _httpClient = httpClient ?? new HttpClient();
        _ocspUrl = ocspUrl;
        _timeoutSeconds = timeoutSeconds;
        _skipSslValidation = skipSslValidation;

        if (_httpClient != null)
        {
            _httpClient.Timeout = TimeSpan.FromSeconds(_timeoutSeconds);
        }
    }

    /// <summary>
    /// Проверить отзыв сертификата через OCSP
    /// </summary>
    /// <param name="certificate">Сертификат для проверки</param>
    /// <param name="issuerCertificate">Сертификат издателя (опционально)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Результат проверки отзыва (true - отозван, false - не отозван, null - неизвестно)</returns>
    public async Task<OcspValidationResult> CheckCertificateRevocationAsync(
        X509Certificate2 certificate,
        X509Certificate2? issuerCertificate = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Проверка отзыва сертификата через OCSP (серийный номер: {SerialNumber})", certificate.SerialNumber);

            var result = new OcspValidationResult
            {
                IsRevoked = false,
                Status = OcspCertificateStatus.Unknown,
                CheckedAt = DateTime.UtcNow
            };

            // 1. Определяем URL OCSP сервера
            var ocspUrl = await GetOcspUrlAsync(certificate, issuerCertificate);
            if (string.IsNullOrEmpty(ocspUrl))
            {
                result.ErrorMessage = "OCSP URL не найден";
                _logger.LogWarning(result.ErrorMessage);
                return result;
            }

            // 2. Формируем OCSP запрос
            var ocspRequest = await BuildOcspRequestAsync(certificate, issuerCertificate, cancellationToken);
            if (ocspRequest == null || ocspRequest.Length == 0)
            {
                result.ErrorMessage = "Не удалось сформировать OCSP запрос";
                _logger.LogWarning(result.ErrorMessage);
                return result;
            }

            // 3. Отправляем OCSP запрос
            var ocspResponse = await SendOcspRequestAsync(ocspUrl, ocspRequest, cancellationToken);
            if (ocspResponse == null || ocspResponse.Length == 0)
            {
                result.ErrorMessage = "Не удалось получить OCSP ответ";
                _logger.LogWarning(result.ErrorMessage);
                return result;
            }

            // 4. Парсим OCSP ответ
            var parsedResponse = await ParseOcspResponseAsync(ocspResponse, cancellationToken);
            if (parsedResponse == null)
            {
                result.ErrorMessage = "Не удалось разобрать OCSP ответ";
                _logger.LogWarning(result.ErrorMessage);
                return result;
            }

            result.Status = parsedResponse.Status;
            result.IsRevoked = parsedResponse.Status == OcspCertificateStatus.Revoked;
            result.RevokedAt = parsedResponse.RevokedAt;
            result.ThisUpdate = parsedResponse.ThisUpdate;
            result.NextUpdate = parsedResponse.NextUpdate;

            _logger.LogInformation("OCSP проверка завершена. Статус: {Status}, Отозван: {IsRevoked}", 
                parsedResponse.Status, result.IsRevoked);

            return result;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Ошибка при отправке OCSP запроса");
            return new OcspValidationResult
            {
                IsRevoked = false,
                Status = OcspCertificateStatus.Unknown,
                ErrorMessage = $"Ошибка при отправке OCSP запроса: {ex.Message}",
                CheckedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при проверке отзыва через OCSP");
            return new OcspValidationResult
            {
                IsRevoked = false,
                Status = OcspCertificateStatus.Unknown,
                ErrorMessage = $"Ошибка при проверке отзыва: {ex.Message}",
                CheckedAt = DateTime.UtcNow
            };
        }
    }

    /// <summary>
    /// Получить URL OCSP сервера из сертификата или AIA расширения
    /// </summary>
    private async Task<string?> GetOcspUrlAsync(X509Certificate2 certificate, X509Certificate2? issuerCertificate)
    {
        try
        {
            // Если URL указан в конфигурации, используем его
            if (!string.IsNullOrEmpty(_ocspUrl))
            {
                return _ocspUrl;
            }

            // Пытаемся извлечь URL из AIA (Authority Information Access) расширения сертификата
            // AIA может содержать OCSP URL в формате:
            // OCSP - URI:http://ocsp.example.com
            
            // Временная заглушка: требуется полная реализация парсинга ASN.1 расширений
            // Для ГОСТ сертификатов может потребоваться специальная обработка
            
            _logger.LogWarning("Извлечение OCSP URL из сертификата: требуется полная реализация парсинга AIA расширений");
            
            await Task.CompletedTask;
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при извлечении OCSP URL из сертификата");
            return null;
        }
    }

    /// <summary>
    /// Построить OCSP запрос (ASN.1 структура)
    /// </summary>
    private async Task<byte[]?> BuildOcspRequestAsync(
        X509Certificate2 certificate,
        X509Certificate2? issuerCertificate,
        CancellationToken cancellationToken)
    {
        try
        {
            // Формирование OCSP запроса в формате ASN.1
            // OCSP Request содержит:
            // - Serial number сертификата
            // - Issuer name hash
            // - Issuer key hash
            // - Hash algorithm
            
            // Временная заглушка: требуется полная реализация построения ASN.1 структуры OCSP Request
            // Для ГОСТ сертификатов может потребоваться использование GOST R 34.11-94 или GOST R 34.11-2012
            
            _logger.LogWarning("Построение OCSP запроса: требуется полная реализация ASN.1 структуры");
            
            await Task.CompletedTask;
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при построении OCSP запроса");
            return null;
        }
    }

    /// <summary>
    /// Отправить OCSP запрос на сервер
    /// </summary>
    private async Task<byte[]?> SendOcspRequestAsync(
        string ocspUrl,
        byte[] ocspRequest,
        CancellationToken cancellationToken)
    {
        try
        {
            if (_httpClient == null)
            {
                _logger.LogError("HTTP клиент не инициализирован");
                return null;
            }

            _logger.LogDebug("Отправка OCSP запроса на {OcspUrl} (размер запроса: {RequestSize})", 
                ocspUrl, ocspRequest.Length);

            // OCSP запросы обычно отправляются через POST с Content-Type: application/ocsp-request
            var content = new ByteArrayContent(ocspRequest);
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/ocsp-request");
            
            // Некоторые OCSP серверы поддерживают GET запросы с base64-encoded запросом в URL
            // Для простоты используем POST
            
            var response = await _httpClient.PostAsync(ocspUrl, content, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("OCSP сервер вернул ошибку: {StatusCode} {ReasonPhrase}", 
                    response.StatusCode, response.ReasonPhrase);
                return null;
            }

            var responseData = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            
            _logger.LogDebug("Получен OCSP ответ (размер: {ResponseSize})", responseData.Length);
            
            return responseData;
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "OCSP запрос превысил таймаут");
            return null;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Ошибка при отправке OCSP запроса");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Неожиданная ошибка при отправке OCSP запроса");
            return null;
        }
    }

    /// <summary>
    /// Разобрать OCSP ответ (ASN.1 структура)
    /// </summary>
    private async Task<OcspResponse?> ParseOcspResponseAsync(
        byte[] ocspResponse,
        CancellationToken cancellationToken)
    {
        try
        {
            // Парсинг OCSP ответа в формате ASN.1
            // OCSP Response содержит:
            // - ResponseStatus (successful, malformedRequest, internalError, tryLater, sigRequired, unauthorized)
            // - ResponseBytes (ResponseType, Response)
            // - Response содержит:
            //   - TBSResponseData (Version, ResponderID, ProducedAt, Responses, ResponseExtensions)
            //   - ResponseStatus (good, revoked, unknown)
            //   - RevokedInfo (RevocationTime, RevocationReason) - если revoked
            //   - ThisUpdate, NextUpdate - если good или revoked
            
            // Временная заглушка: требуется полная реализация парсинга ASN.1 структуры OCSP Response
            // Для ГОСТ сертификатов может потребоваться специальная обработка
            
            _logger.LogWarning("Парсинг OCSP ответа: требуется полная реализация ASN.1 структуры");
            
            await Task.CompletedTask;
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при разборе OCSP ответа");
            return null;
        }
    }
}

/// <summary>
/// Результат проверки отзыва сертификата через OCSP
/// </summary>
public class OcspValidationResult
{
    /// <summary>
    /// Отозван ли сертификат
    /// </summary>
    public bool IsRevoked { get; set; }

    /// <summary>
    /// Статус сертификата
    /// </summary>
    public OcspCertificateStatus Status { get; set; }

    /// <summary>
    /// Дата и время отзыва (если отозван)
    /// </summary>
    public DateTime? RevokedAt { get; set; }

    /// <summary>
    /// Время обновления статуса OCSP сервером
    /// </summary>
    public DateTime? ThisUpdate { get; set; }

    /// <summary>
    /// Время следующего обновления статуса
    /// </summary>
    public DateTime? NextUpdate { get; set; }

    /// <summary>
    /// Время проверки
    /// </summary>
    public DateTime CheckedAt { get; set; }

    /// <summary>
    /// Сообщение об ошибке (если есть)
    /// </summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>
/// Статус сертификата в OCSP ответе
/// </summary>
public enum OcspCertificateStatus
{
    /// <summary>
    /// Неизвестно (ошибка или не удалось определить)
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// Сертификат действителен (не отозван)
    /// </summary>
    Good = 1,

    /// <summary>
    /// Сертификат отозван
    /// </summary>
    Revoked = 2
}

/// <summary>
/// Результат парсинга OCSP ответа
/// </summary>
internal class OcspResponse
{
    public OcspCertificateStatus Status { get; set; }
    public DateTime? RevokedAt { get; set; }
    public DateTime? ThisUpdate { get; set; }
    public DateTime? NextUpdate { get; set; }
}

