using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для работы с электронной подписью документов
/// В продакшене требует интеграции с КриптоПро или КриптоАРМ
/// </summary>
public class DigitalSignatureService : IDigitalSignatureService
{
    private readonly ILogger<DigitalSignatureService> _logger;
    private readonly IConfiguration _configuration;
    private readonly string? _certificateStoreLocation;

    public DigitalSignatureService(
        ILogger<DigitalSignatureService> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
        _certificateStoreLocation = configuration["DigitalSignature:CertificateStoreLocation"];
    }

    public async Task<byte[]> SignDocumentAsync(
        byte[] documentBytes,
        string certificateThumbprint,
        string? password = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Начало подписания документа сертификатом {Thumbprint}", certificateThumbprint);

            // Получаем сертификат
            var certificate = await GetCertificateAsync(certificateThumbprint, password, cancellationToken);
            if (certificate == null)
            {
                throw new InvalidOperationException($"Сертификат с отпечатком {certificateThumbprint} не найден");
            }

            // TODO: В продакшене здесь должна быть реальная интеграция с КриптоПро/КриптоАРМ
            // Пока возвращаем документ с метаданными о подписи
            _logger.LogWarning(
                "Используется заглушка для подписания документа. Сертификат: {Subject}",
                certificate.Subject);

            // В реальной реализации здесь должен быть вызов API КриптоПро или КриптоАРМ
            // Для примера добавляем метаданные в документ
            var signedDocument = await AddSignatureMetadataAsync(documentBytes, certificate, cancellationToken);

            _logger.LogInformation("Документ успешно подписан сертификатом {Subject}", certificate.Subject);

            return signedDocument;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка подписания документа сертификатом {Thumbprint}", certificateThumbprint);
            throw;
        }
    }

    public async Task<byte[]> SignPdfAsync(
        byte[] pdfBytes,
        string certificateThumbprint,
        string? password = null,
        string? reason = null,
        string? location = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Начало подписания PDF документа сертификатом {Thumbprint}", certificateThumbprint);

            var certificate = await GetCertificateAsync(certificateThumbprint, password, cancellationToken);
            if (certificate == null)
            {
                throw new InvalidOperationException($"Сертификат с отпечатком {certificateThumbprint} не найден");
            }

            // TODO: В продакшене здесь должна быть реальная интеграция с КриптоПро/КриптоАРМ для подписания PDF
            // Можно использовать библиотеку типа iTextSharp с интеграцией КриптоПро
            
            _logger.LogWarning(
                "Используется заглушка для подписания PDF. Сертификат: {Subject}",
                certificate.Subject);

            // Временная заглушка
            var signedPdf = await AddSignatureMetadataAsync(pdfBytes, certificate, cancellationToken);

            return signedPdf;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка подписания PDF документа сертификатом {Thumbprint}", certificateThumbprint);
            throw;
        }
    }

    public async Task<DigitalSignatureVerificationResult> VerifySignatureAsync(
        byte[] signedDocumentBytes,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Проверка подписи документа");

            // TODO: В продакшене здесь должна быть реальная проверка подписи через КриптоПро/КриптоАРМ
            
            // Временная заглушка
            await Task.Delay(100, cancellationToken);

            return new DigitalSignatureVerificationResult
            {
                IsValid = false,
                ErrorMessage = "Функция проверки подписи требует интеграции с КриптоПро/КриптоАРМ"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка проверки подписи документа");
            return new DigitalSignatureVerificationResult
            {
                IsValid = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<List<CertificateInfo>> GetAvailableCertificatesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var certificates = new List<CertificateInfo>();

            // Получаем сертификаты из хранилища Windows (CurrentUser)
            var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadOnly);

            try
            {
                foreach (var cert in store.Certificates)
                {
                    if (cert.HasPrivateKey && cert.NotAfter > DateTime.Now)
                    {
                        certificates.Add(new CertificateInfo
                        {
                            Thumbprint = cert.Thumbprint ?? string.Empty,
                            Subject = cert.Subject,
                            Issuer = cert.Issuer,
                            ValidFrom = cert.NotBefore,
                            ValidTo = cert.NotAfter,
                            IsValid = cert.NotAfter > DateTime.Now && cert.NotBefore < DateTime.Now,
                            HasPrivateKey = cert.HasPrivateKey
                        });
                    }
                }
            }
            finally
            {
                store.Close();
            }

            // Если указано другое хранилище, проверяем его тоже
            if (!string.IsNullOrEmpty(_certificateStoreLocation))
            {
                // TODO: Загрузить сертификаты из указанного хранилища
            }

            _logger.LogInformation("Найдено {Count} доступных сертификатов", certificates.Count);

            return await Task.FromResult(certificates);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка получения списка сертификатов");
            return new List<CertificateInfo>();
        }
    }

    public async Task<byte[]> SignDocumentWithMultipleSignaturesAsync(
        byte[] documentBytes,
        List<SignatureInfo> signatures,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Подписание документа {Count} подписями", signatures.Count);

            var signedDocument = documentBytes;

            foreach (var signature in signatures)
            {
                signedDocument = await SignDocumentAsync(
                    signedDocument,
                    signature.CertificateThumbprint,
                    signature.Password,
                    cancellationToken: cancellationToken);
            }

            _logger.LogInformation("Документ успешно подписан {Count} подписями", signatures.Count);

            return signedDocument;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка подписания документа несколькими подписями");
            throw;
        }
    }

    /// <summary>
    /// Получить сертификат по отпечатку
    /// </summary>
    private async Task<X509Certificate2?> GetCertificateAsync(
        string thumbprint,
        string? password,
        CancellationToken cancellationToken)
    {
        try
        {
            // Ищем в хранилище CurrentUser
            var store = new X509Store(StoreName.My, StoreLocation.CurrentUser);
            store.Open(OpenFlags.ReadOnly);

            try
            {
                var certificates = store.Certificates.Find(
                    X509FindType.FindByThumbprint,
                    thumbprint,
                    validOnly: false);

                if (certificates.Count > 0)
                {
                    return certificates[0];
                }
            }
            finally
            {
                store.Close();
            }

            // Если не найден, пробуем LocalMachine
            store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
            store.Open(OpenFlags.ReadOnly);

            try
            {
                var certificates = store.Certificates.Find(
                    X509FindType.FindByThumbprint,
                    thumbprint,
                    validOnly: false);

                if (certificates.Count > 0)
                {
                    return certificates[0];
                }
            }
            finally
            {
                store.Close();
            }

            // TODO: Загрузить из файла или другого источника, если указано в конфигурации
            var certificatePath = _configuration[$"DigitalSignature:Certificates:{thumbprint}:Path"];
            if (!string.IsNullOrEmpty(certificatePath) && File.Exists(certificatePath))
            {
                if (string.IsNullOrEmpty(password))
                {
                    password = _configuration[$"DigitalSignature:Certificates:{thumbprint}:Password"];
                }

                return new X509Certificate2(certificatePath, password);
            }

            _logger.LogWarning("Сертификат с отпечатком {Thumbprint} не найден", thumbprint);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка получения сертификата {Thumbprint}", thumbprint);
            return null;
        }
    }

    /// <summary>
    /// Добавить метаданные подписи в документ (временная заглушка)
    /// </summary>
    private async Task<byte[]> AddSignatureMetadataAsync(
        byte[] documentBytes,
        X509Certificate2 certificate,
        CancellationToken cancellationToken)
    {
        // TODO: В реальной реализации здесь должна быть интеграция с КриптоПро/КриптоАРМ
        // Пока просто добавляем информацию о подписи в конец документа (для примера)
        
        var signatureInfo = $"\n\n--- ЦИФРОВАЯ ПОДПИСЬ ---\n" +
                           $"Подписан: {certificate.Subject}\n" +
                           $"Издатель: {certificate.Issuer}\n" +
                           $"Дата подписания: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}\n" +
                           $"Отпечаток: {certificate.Thumbprint}\n" +
                           $"--- КОНЕЦ ПОДПИСИ ---";

        var signatureBytes = System.Text.Encoding.UTF8.GetBytes(signatureInfo);
        var signedDocument = new byte[documentBytes.Length + signatureBytes.Length];
        
        Array.Copy(documentBytes, 0, signedDocument, 0, documentBytes.Length);
        Array.Copy(signatureBytes, 0, signedDocument, documentBytes.Length, signatureBytes.Length);

        return await Task.FromResult(signedDocument);
    }
}





