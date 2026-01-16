using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для управления согласиями пациентов (МОДУЛЬ 5)
/// </summary>
public class PatientConsentService : IPatientConsentService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<PatientConsentService> _logger;

    public PatientConsentService(
        RehabCenterDbContext context,
        ILogger<PatientConsentService> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Проверить наличие активного согласия для действия
    /// </summary>
    public async Task<bool> HasConsentAsync(
        Guid patientId,
        string consentType,
        string scope,
        CancellationToken cancellationToken = default)
    {
        var activeConsents = await _context.PatientConsents
            .Where(c => c.PatientId == patientId &&
                       c.ConsentType == consentType &&
                       c.IsActive &&
                       !c.IsDeleted &&
                       (c.ExpiresAt == null || c.ExpiresAt > DateTime.UtcNow) &&
                       c.RevokedAt == null)
            .ToListAsync(cancellationToken);

        if (!activeConsents.Any())
        {
            _logger.LogDebug(
                "Согласие не найдено: PatientId={PatientId}, ConsentType={ConsentType}, Scope={Scope}",
                patientId, consentType, scope);
            return false;
        }

        // Проверяем scope в каждом согласии
        foreach (var consent in activeConsents)
        {
            if (CheckScope(consent.Scope, scope))
            {
                _logger.LogDebug(
                    "Согласие найдено: PatientId={PatientId}, ConsentType={ConsentType}, Scope={Scope}, ConsentId={ConsentId}",
                    patientId, consentType, scope, consent.Id);
                return true;
            }
        }

        _logger.LogDebug(
            "Согласие не найдено для scope: PatientId={PatientId}, ConsentType={ConsentType}, Scope={Scope}",
            patientId, consentType, scope);
        return false;
    }

    /// <summary>
    /// Проверить наличие активного согласия для нескольких scope
    /// </summary>
    public async Task<Dictionary<string, bool>> CheckMultipleScopesAsync(
        Guid patientId,
        string consentType,
        List<string> scopes,
        CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<string, bool>();

        foreach (var scope in scopes)
        {
            result[scope] = await HasConsentAsync(patientId, consentType, scope, cancellationToken);
        }

        return result;
    }

    /// <summary>
    /// Создать согласие пациента
    /// </summary>
    public async Task<PatientConsent> CreateConsentAsync(
        Guid patientId,
        string consentType,
        Dictionary<string, object> scope,
        DateTime? expiresAt = null,
        string? consentMethod = null,
        string? ipAddress = null,
        string? userAgent = null,
        string? digitalSignature = null,
        string? consentDocumentVersion = null,
        CancellationToken cancellationToken = default)
    {
        // Проверяем, что пациент существует
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.Id == patientId && !p.IsDeleted, cancellationToken);

        if (patient == null)
            throw new KeyNotFoundException($"Patient with ID {patientId} not found");

        var consent = new PatientConsent
        {
            PatientId = patientId,
            ConsentType = consentType,
            Scope = JsonSerializer.Serialize(scope),
            ConsentDate = DateTime.UtcNow,
            ExpiresAt = expiresAt,
            IsActive = true,
            ConsentMethod = consentMethod ?? "Electronic",
            IpAddress = ipAddress,
            UserAgent = userAgent,
            DigitalSignature = digitalSignature,
            ConsentDocumentVersion = consentDocumentVersion
        };

        _context.PatientConsents.Add(consent);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Создано согласие: PatientId={PatientId}, ConsentType={ConsentType}, ConsentId={ConsentId}",
            patientId, consentType, consent.Id);

        return consent;
    }

    /// <summary>
    /// Отозвать согласие
    /// </summary>
    public async Task<bool> RevokeConsentAsync(
        Guid consentId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var consent = await _context.PatientConsents
            .FirstOrDefaultAsync(c => c.Id == consentId && !c.IsDeleted, cancellationToken);

        if (consent == null)
            return false;

        if (consent.RevokedAt.HasValue)
        {
            _logger.LogWarning(
                "Попытка отозвать уже отозванное согласие: ConsentId={ConsentId}",
                consentId);
            return false;
        }

        consent.IsActive = false;
        consent.RevokedAt = DateTime.UtcNow;
        consent.RevocationReason = reason;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Согласие отозвано: ConsentId={ConsentId}, Reason={Reason}",
            consentId, reason);

        return true;
    }

    /// <summary>
    /// Получить все активные согласия пациента
    /// </summary>
    public async Task<List<PatientConsent>> GetActiveConsentsAsync(
        Guid patientId,
        string? consentType = null,
        CancellationToken cancellationToken = default)
    {
        var query = _context.PatientConsents
            .Where(c => c.PatientId == patientId &&
                       c.IsActive &&
                       !c.IsDeleted &&
                       (c.ExpiresAt == null || c.ExpiresAt > DateTime.UtcNow) &&
                       c.RevokedAt == null)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(consentType))
        {
            query = query.Where(c => c.ConsentType == consentType);
        }

        return await query
            .OrderByDescending(c => c.ConsentDate)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Получить согласие по ID
    /// </summary>
    public async Task<PatientConsent?> GetConsentByIdAsync(
        Guid consentId,
        CancellationToken cancellationToken = default)
    {
        return await _context.PatientConsents
            .Include(c => c.Patient)
            .FirstOrDefaultAsync(c => c.Id == consentId && !c.IsDeleted, cancellationToken);
    }

    /// <summary>
    /// Проверить, требуется ли согласие для действия
    /// </summary>
    public async Task<bool> IsConsentRequiredAsync(
        string consentType,
        string scope,
        CancellationToken cancellationToken = default)
    {
        // Логика определения необходимости согласия
        // Можно настроить в конфигурации или БД

        // По умолчанию требуются согласия для:
        // - DataSharing (передача данных)
        // - EMKIntegration (интеграция с ЭМК)
        // - Research (исследования)
        // - Marketing (маркетинг)

        var consentRequiredTypes = new[]
        {
            ConsentTypes.DataSharing,
            ConsentTypes.EMKIntegration,
            ConsentTypes.Research,
            ConsentTypes.Marketing
        };

        return consentRequiredTypes.Contains(consentType);
    }

    #region Private Methods

    /// <summary>
    /// Проверить, разрешен ли scope в согласии
    /// </summary>
    private bool CheckScope(string scopeJson, string requiredScope)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(scopeJson) || scopeJson == "{}")
                return false;

            var scope = JsonSerializer.Deserialize<Dictionary<string, object>>(scopeJson);
            if (scope == null)
                return false;

            // Проверяем прямое совпадение
            if (scope.TryGetValue(requiredScope, out var value))
            {
                if (value is bool boolValue)
                    return boolValue;
                if (value is JsonElement jsonElement && jsonElement.ValueKind == JsonValueKind.True)
                    return true;
            }

            // Проверяем вложенные структуры (например, share: ["EMK", "Insurance"])
            if (requiredScope.Contains(":"))
            {
                var parts = requiredScope.Split(':', 2);
                if (parts.Length == 2 && scope.TryGetValue(parts[0], out var nestedValue))
                {
                    if (nestedValue is JsonElement nestedElement)
                    {
                        if (nestedElement.ValueKind == JsonValueKind.Array)
                        {
                            var array = nestedElement.EnumerateArray();
                            return array.Any(item => item.GetString() == parts[1]);
                        }
                    }
                }
            }

            return false;
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Ошибка при парсинге scope согласия: {ScopeJson}", scopeJson);
            return false;
        }
    }

    #endregion
}

