namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для проверки цифровых подписей с использованием ГОСТ криптографии (CryptoPro)
/// Поддерживает форматы CAdES-BES и CAdES-X Long Type 1 (для интеграции с ЕГИСЗ)
/// </summary>
public interface ICryptoProValidationService
{
    /// <summary>
    /// Проверить цифровую подпись документа (CAdES-BES/X Long Type 1)
    /// </summary>
    /// <param name="documentData">Данные документа (хэш или полный документ)</param>
    /// <param name="signature">Цифровая подпись в формате CAdES</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Результат проверки подписи</returns>
    Task<CryptoProValidationResult> ValidateSignatureAsync(
        byte[] documentData,
        byte[] signature,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить цифровую подпись документа по хэшу
    /// </summary>
    /// <param name="documentHash">Хэш документа (GOST R 34.11-94 или GOST R 34.11-2012)</param>
    /// <param name="signature">Цифровая подпись в формате CAdES</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Результат проверки подписи</returns>
    Task<CryptoProValidationResult> ValidateSignatureByHashAsync(
        byte[] documentHash,
        byte[] signature,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить сертификат подписанта (валидность, срок действия, отзыв через OCSP)
    /// </summary>
    /// <param name="certificate">Сертификат в формате X.509</param>
    /// <param name="checkRevocation">Проверять ли отзыв через OCSP</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Результат проверки сертификата</returns>
    Task<CertificateValidationResult> ValidateCertificateAsync(
        byte[] certificate,
        bool checkRevocation = true,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить информацию о подписанте из подписи
    /// </summary>
    /// <param name="signature">Цифровая подпись в формате CAdES</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Информация о подписанте (ФИО, должность, OID и т.д.)</returns>
    Task<SignerInfo?> GetSignerInfoAsync(
        byte[] signature,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Результат проверки цифровой подписи
/// </summary>
public class CryptoProValidationResult
{
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
    public CertificateValidationResult? CertificateValidation { get; set; }
    public SignerInfo? SignerInfo { get; set; }
    public DateTime? SigningTime { get; set; }
    public string? SignatureFormat { get; set; } // CAdES-BES, CAdES-X Long Type 1
}

/// <summary>
/// Результат проверки сертификата
/// </summary>
public class CertificateValidationResult
{
    public bool IsValid { get; set; }
    public bool IsRevoked { get; set; }
    public DateTime? ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }
    public string? ErrorMessage { get; set; }
    public string? CertificateSerialNumber { get; set; }
    public string? Issuer { get; set; }
    public string? Subject { get; set; }
}

/// <summary>
/// Информация о подписанте
/// </summary>
public class SignerInfo
{
    public string? FullName { get; set; }
    public string? Position { get; set; }
    public string? Organization { get; set; }
    public string? Oid { get; set; } // OID из ФРМР
    public string? Email { get; set; }
    public byte[]? Certificate { get; set; }
}

