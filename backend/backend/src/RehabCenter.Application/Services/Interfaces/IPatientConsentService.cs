using RehabCenter.Core.Entities;

namespace RehabCenter.Application.Services.Interfaces;

/// <summary>
/// Сервис для управления согласиями пациентов (МОДУЛЬ 5)
/// </summary>
public interface IPatientConsentService
{
    /// <summary>
    /// Проверить наличие активного согласия для действия
    /// </summary>
    Task<bool> HasConsentAsync(
        Guid patientId,
        string consentType,
        string scope,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить наличие активного согласия для нескольких scope
    /// </summary>
    Task<Dictionary<string, bool>> CheckMultipleScopesAsync(
        Guid patientId,
        string consentType,
        List<string> scopes,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Создать согласие пациента
    /// </summary>
    Task<PatientConsent> CreateConsentAsync(
        Guid patientId,
        string consentType,
        Dictionary<string, object> scope,
        DateTime? expiresAt = null,
        string? consentMethod = null,
        string? ipAddress = null,
        string? userAgent = null,
        string? digitalSignature = null,
        string? consentDocumentVersion = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Отозвать согласие
    /// </summary>
    Task<bool> RevokeConsentAsync(
        Guid consentId,
        string? reason = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить все активные согласия пациента
    /// </summary>
    Task<List<PatientConsent>> GetActiveConsentsAsync(
        Guid patientId,
        string? consentType = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Получить согласие по ID
    /// </summary>
    Task<PatientConsent?> GetConsentByIdAsync(
        Guid consentId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Проверить, требуется ли согласие для действия
    /// </summary>
    Task<bool> IsConsentRequiredAsync(
        string consentType,
        string scope,
        CancellationToken cancellationToken = default);
}

