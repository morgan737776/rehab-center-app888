using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Identity;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using System.Security.Cryptography;
using System.Text;

namespace RehabCenter.Application.Services;

/// <summary>
/// Сервис для обработки экстренного доступа (Break-glass Access)
/// </summary>
public class BreakGlassService : IBreakGlassService
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<BreakGlassService> _logger;
    private readonly IAuditService _auditService;
    private readonly IEmailService? _emailService;
    private readonly ISmsService? _smsService;
    private readonly IPushNotificationService? _pushService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPatientConsentService? _consentService;
    private readonly string? _chiefDoctorEmail;
    private readonly string? _securityServiceEmail;

    public BreakGlassService(
        RehabCenterDbContext context,
        ILogger<BreakGlassService> logger,
        IAuditService auditService,
        UserManager<ApplicationUser> userManager,
        IEmailService? emailService = null,
        ISmsService? smsService = null,
        IPushNotificationService? pushService = null,
        IPatientConsentService? consentService = null,
        Microsoft.Extensions.Configuration.IConfiguration? configuration = null)
    {
        _context = context;
        _logger = logger;
        _auditService = auditService;
        _userManager = userManager;
        _emailService = emailService;
        _smsService = smsService;
        _pushService = pushService;
        _consentService = consentService;
        _chiefDoctorEmail = configuration?["BreakGlass:ChiefDoctorEmail"];
        _securityServiceEmail = configuration?["BreakGlass:SecurityServiceEmail"];
    }

    public async Task<BreakGlassAccessResult> RequestAccessAsync(
        Guid userId,
        Guid resourceId,
        string resourceType,
        string reason,
        int durationMinutes = 30,
        string? ipAddress = null,
        string? userAgent = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Причина доступа обязательна для экстренного доступа", nameof(reason));
        }

        // Получаем пользователя
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user == null)
        {
            throw new InvalidOperationException($"Пользователь с ID {userId} не найден");
        }

        // МОДУЛЬ 5: Проверка согласия пациента перед предоставлением экстренного доступа
        if (resourceType == "Patient" && _consentService != null)
        {
            var hasConsent = await _consentService.HasConsentAsync(
                resourceId,
                ConsentTypes.DataProcessing,
                ConsentScopes.Read,
                cancellationToken);

            if (!hasConsent)
            {
                _logger.LogWarning(
                    "⚠️ ЭКСТРЕННЫЙ ДОСТУП запрошен БЕЗ СОГЛАСИЯ пациента: " +
                    "User={UserId}, PatientId={PatientId}, Reason=\"{Reason}\"",
                    userId, resourceId, reason);

                // Добавляем информацию об отсутствии согласия в reason
                reason = $"{reason} [ВНИМАНИЕ: Согласие пациента отсутствует]";
            }
            else
            {
                _logger.LogInformation(
                    "Экстренный доступ запрошен с активным согласием пациента: " +
                    "User={UserId}, PatientId={PatientId}",
                    userId, resourceId);
            }
        }

        // Генерируем токен доступа
        var accessToken = GenerateAccessToken();

        // Время начала и окончания доступа
        var startTime = DateTime.UtcNow;
        var expiresAt = startTime.AddMinutes(durationMinutes);

        // Создаем запись о доступе
        var breakGlassAccess = new BreakGlassAccess
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ResourceId = resourceId,
            ResourceType = resourceType,
            Reason = reason,
            AccessToken = accessToken,
            StartTime = startTime,
            ExpiresAt = expiresAt,
            IsActive = true,
            IpAddress = ipAddress,
            UserAgent = userAgent,
            CreatedAt = startTime
        };

        _context.BreakGlassAccesses.Add(breakGlassAccess);
        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogWarning(
            "⚠️ ЭКСТРЕННЫЙ ДОСТУП запрошен: User={UserId} ({UserName}), Resource={ResourceType}/{ResourceId}, " +
            "Reason=\"{Reason}\", Expires={ExpiresAt}, IP={IpAddress}",
            userId, user.UserName, resourceType, resourceId, reason, expiresAt, breakGlassAccess.IpAddress);

        // Логируем в AuditLog с высоким приоритетом
        await _auditService.LogActionAsync(
            userId: userId.ToString(),
            action: "BREAK_GLASS_ACCESS_REQUESTED",
            entityType: resourceType,
            entityId: resourceId.ToString(),
            description: $"⚠️ ЭКСТРЕННЫЙ ДОСТУП: {reason}",
            ipAddress: breakGlassAccess.IpAddress,
            userAgent: breakGlassAccess.UserAgent,
            changes: new Dictionary<string, object>
            {
                { "AccessToken", accessToken },
                { "ExpiresAt", expiresAt },
                { "DurationMinutes", durationMinutes }
            },
            correlationId: null,
            cancellationToken);

        // Отправляем уведомления главврачу и службе безопасности
        await SendBreakGlassAlertsAsync(user, resourceId, resourceType, reason, breakGlassAccess.IpAddress, cancellationToken);

        // Получаем имя пользователя
        var staff = await _context.Staff
            .FirstOrDefaultAsync(s => s.UserId == userId && !s.IsDeleted, cancellationToken);
        var userName = staff != null ? staff.FullName : user.UserName ?? "Неизвестный пользователь";

        return new BreakGlassAccessResult
        {
            AccessId = breakGlassAccess.Id,
            AccessToken = accessToken,
            ExpiresAt = expiresAt,
            DurationMinutes = durationMinutes,
            Reason = reason,
            UserId = userId,
            UserName = userName,
            ResourceId = resourceId,
            ResourceType = resourceType
        };
    }

    public async Task<bool> IsAccessActiveAsync(
        Guid userId,
        Guid resourceId,
        string resourceType,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        var activeAccess = await _context.BreakGlassAccesses
            .Where(a =>
                a.UserId == userId
                && a.ResourceId == resourceId
                && a.ResourceType == resourceType
                && a.IsActive
                && !a.IsDeleted
                && a.StartTime <= now
                && a.ExpiresAt > now
                && a.RevokedAt == null)
            .FirstOrDefaultAsync(cancellationToken);

        return activeAccess != null;
    }

    public async Task RevokeAccessAsync(
        Guid accessId,
        Guid revokedByUserId,
        string? reason = null,
        CancellationToken cancellationToken = default)
    {
        var access = await _context.BreakGlassAccesses
            .FirstOrDefaultAsync(a => a.Id == accessId && !a.IsDeleted, cancellationToken);

        if (access == null)
        {
            throw new InvalidOperationException($"Экстренный доступ с ID {accessId} не найден");
        }

        if (!access.IsActive || access.RevokedAt.HasValue)
        {
            throw new InvalidOperationException("Экстренный доступ уже отозван или неактивен");
        }

        access.IsActive = false;
        access.RevokedAt = DateTime.UtcNow;
        access.RevokedByUserId = revokedByUserId;
        access.RevocationReason = reason;
        access.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Экстренный доступ отозван: AccessId={AccessId}, RevokedBy={RevokedByUserId}, Reason=\"{Reason}\"",
            accessId, revokedByUserId, reason);

        // Логируем отзыв доступа
        await _auditService.LogActionAsync(
            userId: revokedByUserId.ToString(),
            action: "BREAK_GLASS_ACCESS_REVOKED",
            entityType: access.ResourceType,
            entityId: access.ResourceId.ToString(),
            description: $"Отозван экстренный доступ. Причина: {reason ?? "Не указана"}",
            changes: new Dictionary<string, object>
            {
                { "OriginalAccessId", accessId },
                { "OriginalUserId", access.UserId.ToString() },
                { "RevocationReason", reason ?? "Не указана" }
            },
            correlationId: null,
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Генерация токена доступа
    /// </summary>
    private string GenerateAccessToken()
    {
        using var rng = RandomNumberGenerator.Create();
        var bytes = new byte[32];
        rng.GetBytes(bytes);
        return Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(bytes);
    }

    /// <summary>
    /// Отправка уведомлений главврачу и службе безопасности
    /// </summary>
    private async Task SendBreakGlassAlertsAsync(
        ApplicationUser user,
        Guid resourceId,
        string resourceType,
        string reason,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        try
        {
            // Получаем пользователей с ролью Admin или Manager для уведомлений
            var adminUsers = await _userManager.GetUsersInRoleAsync("Admin");
            var managerUsers = await _userManager.GetUsersInRoleAsync("Manager");
            var allRecipients = adminUsers.Union(managerUsers).Distinct().ToList();

            var userStaff = await _context.Staff
                .FirstOrDefaultAsync(s => s.UserId == user.Id && !s.IsDeleted, cancellationToken);
            var userName = userStaff != null ? userStaff.FullName : user.UserName ?? "Неизвестный пользователь";

            var emailSubject = $"⚠️ ЭКСТРЕННЫЙ ДОСТУП: {userName} запросил доступ к {resourceType}";
            var emailBody = $@"
                <html>
                <body style='font-family: Arial, sans-serif;'>
                    <h2 style='color: #d32f2f;'>⚠️ ЭКСТРЕННЫЙ ДОСТУП ЗАПРОШЕН</h2>
                    <p><strong>Время:</strong> {DateTime.UtcNow:dd.MM.yyyy HH:mm:ss} UTC</p>
                    <p><strong>Пользователь:</strong> {userName} ({user.Email})</p>
                    <p><strong>Ресурс:</strong> {resourceType} (ID: {resourceId})</p>
                    <p><strong>Причина:</strong> {reason}</p>
                    <p><strong>IP адрес:</strong> {ipAddress ?? "Не указан"}</p>
                    <hr/>
                    <p style='color: #666; font-size: 12px;'>
                        Это автоматическое уведомление о запросе экстренного доступа. 
                        Пожалуйста, проверьте журнал аудита для деталей.
                    </p>
                </body>
                </html>";

            var smsMessage = $"⚠️ ЭКСТРЕННЫЙ ДОСТУП: {userName} запросил доступ к {resourceType}. Причина: {reason}";

            // Отправляем email уведомления
            if (_emailService != null)
            {
                foreach (var recipient in allRecipients.Where(u => !string.IsNullOrEmpty(u.Email)))
                {
                    try
                    {
                        await _emailService.SendEmailAsync(
                            recipient.Email!,
                            emailSubject,
                            emailBody,
                            isHtml: true,
                            cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка отправки email уведомления о Break-glass доступе: {Email}", recipient.Email);
                    }
                }

                // Отправляем на специальные email адреса, если настроены
                if (!string.IsNullOrEmpty(_chiefDoctorEmail))
                {
                    try
                    {
                        await _emailService.SendEmailAsync(_chiefDoctorEmail, emailSubject, emailBody, isHtml: true, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка отправки email главврачу: {Email}", _chiefDoctorEmail);
                    }
                }

                if (!string.IsNullOrEmpty(_securityServiceEmail))
                {
                    try
                    {
                        await _emailService.SendEmailAsync(_securityServiceEmail, emailSubject, emailBody, isHtml: true, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Ошибка отправки email службе безопасности: {Email}", _securityServiceEmail);
                    }
                }
            }

            // Отправляем SMS уведомления (только главврачу и службе безопасности, если есть телефоны)
            if (_smsService != null)
            {
                // TODO: Добавить телефоны главврача и службы безопасности в конфигурацию
                // Пока пропускаем SMS
            }

            // Отправляем Push уведомления всем Admin и Manager
            if (_pushService != null)
            {
                var recipientIds = allRecipients.Select(u => u.Id.ToString()).ToList();
                try
                {
                    await _pushService.SendPushToGroupAsync(
                        recipientIds,
                        "⚠️ ЭКСТРЕННЫЙ ДОСТУП",
                        $"{userName} запросил доступ к {resourceType}",
                        new Dictionary<string, object>
                        {
                            { "type", "break_glass_access" },
                            { "userId", user.Id.ToString() },
                            { "resourceType", resourceType },
                            { "resourceId", resourceId.ToString() },
                            { "reason", reason }
                        },
                        cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка отправки push уведомлений о Break-glass доступе");
                }
            }
        }
        catch (Exception ex)
        {
            // Логируем ошибку, но не прерываем процесс
            _logger.LogError(ex, "Ошибка отправки уведомлений о Break-glass доступе");
        }
    }

}

