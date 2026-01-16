namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для работы с электронной подписью документов
/// </summary>
public interface IDigitalSignatureService
{
    /// <summary>
    /// Подписать документ сертификатом
    /// </summary>
    Task<byte[]> SignDocumentAsync(
        byte[] documentBytes,
        string certificateThumbprint,
        string? password = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Подписать PDF документ
    /// </summary>
    Task<byte[]> SignPdfAsync(
        byte[] pdfBytes,
        string certificateThumbprint,
        string? password = null,
        string? reason = null,
        string? location = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить подлинность подписи документа
    /// </summary>
    Task<DigitalSignatureVerificationResult> VerifySignatureAsync(
        byte[] signedDocumentBytes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить список доступных сертификатов
    /// </summary>
    Task<List<CertificateInfo>> GetAvailableCertificatesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Подписать документ несколькими подписями
    /// </summary>
    Task<byte[]> SignDocumentWithMultipleSignaturesAsync(
        byte[] documentBytes,
        List<SignatureInfo> signatures,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Результат проверки подписи
/// </summary>
public class DigitalSignatureVerificationResult
{
    public bool IsValid { get; set; }
    public string? SignerName { get; set; }
    public DateTime? SigningDate { get; set; }
    public string? CertificateSubject { get; set; }
    public string? CertificateIssuer { get; set; }
    public DateTime? CertificateValidFrom { get; set; }
    public DateTime? CertificateValidTo { get; set; }
    public string? ErrorMessage { get; set; }
    public List<string> Warnings { get; set; } = new();
}

/// <summary>
/// Информация о сертификате
/// </summary>
public class CertificateInfo
{
    public string Thumbprint { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    public bool IsValid { get; set; }
    public bool HasPrivateKey { get; set; }
}

/// <summary>
/// Информация о подписи
/// </summary>
public class SignatureInfo
{
    public string CertificateThumbprint { get; set; } = string.Empty;
    public string? Password { get; set; }
    public string? Reason { get; set; }
    public string? Location { get; set; }
    public string? SignerName { get; set; }
}





